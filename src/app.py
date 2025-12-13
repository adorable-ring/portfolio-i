import os
import yaml
import pdfplumber
from typing import List, Dict
from pathlib import Path
from dotenv import load_dotenv
from utils import load_yaml_config
from prompt_builder import build_prompt_from_config
from langchain_core.prompts import ChatPromptTemplate
from langchain_core.output_parsers import StrOutputParser
from vectordb import VectorDB
from langchain_groq import ChatGroq
from paths import APP_CONFIG_FPATH, PROMPT_CONFIG_PATH, OUTPUTS_DIR

# Load environment variables
load_dotenv()

# Load prompt configuration
def load_prompt_cfg():
    cfg_path = Path(__file__).parent/"config"/"prompt_config.yaml"
    with cfg_path.open("r", encoding="utf-8") as f:
        return yaml.safe_load(f)["prompt_cfg"]

# Load documents
def load_documents() -> List[Dict]:
    results = []

    # Path to the data directory: /waves/data/
    project_root = Path(__file__).resolve().parent.parent
    data_dir = project_root / "data"

    # Iterate over all PDFs in /waves/data/
    for pdf_path in sorted(data_dir.glob("*.pdf")):
        with pdfplumber.open(pdf_path) as pdf:
            # Concatenate text from all pages
            pages_text = []
            for page in pdf.pages:
                text = page.extract_text() or ""  
                pages_text.append(text)

            full_text = "\n".join(pages_text).strip()

            # Add non-empty docs
            if full_text:
                results.append({
                    "text": full_text,
                    "pdf_path": str(pdf_path)
                })

    return results


class RAGAssistant:
    # Initialize the RAGAssistant
    def __init__(self):
        # Initialize LLM - check for available API keys in order of preference
        self.llm = self._initialize_llm()
        if not self.llm:
            raise ValueError(
                "No valid API key found. Please set one of: "
                "OPENAI_API_KEY, GROQ_API_KEY, or GOOGLE_API_KEY in your .env file"
            )

        # Initialize vector database
        self.vector_db = VectorDB()

        # Create RAG prompt template
        cfg = load_prompt_cfg()
        template = f"""
        Role: {cfg['role']}
        Goal: {cfg['goal']}
        Instruction: {cfg['instruction']}
        Constraints:
        {cfg['output_constraints']}
        Output format:
        {cfg['output_format']}
        Style:
        {cfg['style_or_tone']}

        Use only the context below to answer.
        Context:
        {{context}}

        Question: {{question}}

        Answer:
        """
        self.prompt_template = ChatPromptTemplate.from_template(template)

        # Create the chain
        self.chain = self.prompt_template | self.llm | StrOutputParser()

        print("RAG Assistant initialized successfully")

    def _initialize_llm(self):
        """
        Initialize the LLM by checking for available API keys.
        Tries OpenAI, Groq, and Google Gemini in that order.
        """
        # Check for OpenAI API key
        if os.getenv("OPENAI_API_KEY"):
            model_name = os.getenv("OPENAI_MODEL", "gpt-4o-mini")
            print(f"Using OpenAI model: {model_name}")
            return ChatOpenAI(
                api_key=os.getenv("OPENAI_API_KEY"), model=model_name, temperature=0.0
            )

        elif os.getenv("GROQ_API_KEY"):
            model_name = os.getenv("GROQ_MODEL", "llama-3.1-8b-instant")
            print(f"Using Groq model: {model_name}")
            return ChatGroq(
                api_key=os.getenv("GROQ_API_KEY"), model=model_name, temperature=0.0
            )

        elif os.getenv("GOOGLE_API_KEY"):
            model_name = os.getenv("GOOGLE_MODEL", "gemini-2.0-flash")
            print(f"Using Google Gemini model: {model_name}")
            return ChatGoogleGenerativeAI(
                google_api_key=os.getenv("GOOGLE_API_KEY"),
                model=model_name,
                temperature=0.0,
            )

        else:
            raise ValueError(
                "No valid API key found. Please set one of: OPENAI_API_KEY, GROQ_API_KEY, or GOOGLE_API_KEY in your .env file"
            )

    def add_documents(self, documents: List) -> None:
        """
        Add documents to the knowledge base.

        Args:
            documents: List of documents
        """
        self.vector_db.add_documents(documents)

    def invoke(self, input: str, n_results: int = 5) -> str:
        """
        Query the RAG assistant.

        Args:
            input: User's input
            n_results: Number of relevant chunks to retrieve

        Returns:
            Dictionary containing the answer and retrieved context
        """
        llm_answer = ""
        # Your implementation here
        relevant_documents = self.vector_db.search(input, n_results=n_results)
        input_data = "\n\n".join(relevant_documents.get("documents", []))
        

        llm_answer = self.chain.invoke({"context": input_data, "question": input})
        return {
            "answer": llm_answer,
            "context": relevant_documents,
        }


def main():
    """Main function to demonstrate the RAG assistant."""
    try:
        # Initialize the RAG assistant            
        print("Initializing RAG Assistant...")
        assistant = RAGAssistant()
        
        # Load sample documents
        print("\nLoading documents...")
        sample_docs = load_documents()
        print(f"Loaded {len(sample_docs)} sample documents")
        
        assistant.add_documents(sample_docs)

        done = False

        while not done:
            question = input("Enter a question or 'quit' to exit: ")
            if question.lower() == "quit":
                done = True
            else:
                result = assistant.invoke(question)
                print(result)
    except Exception as e:
        print(f"Error running RAG assistant: {e}")
        print("Make sure you have set up your .env file with at least one API key:")
        print("- OPENAI_API_KEY (OpenAI GPT models)")
        print("- GROQ_API_KEY (Groq Llama models)")
        print("- GOOGLE_API_KEY (Google Gemini models)")


if __name__ == "__main__":
    main()
