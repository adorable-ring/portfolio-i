import os
import chromadb
from typing import List, Dict, Any
from sentence_transformers import SentenceTransformer
from langchain_community.vectorstores import Chroma
from langchain_community.embeddings import HuggingFaceEmbeddings
from langchain_text_splitters import RecursiveCharacterTextSplitter


class VectorDB:
    """
    A simple vector database wrapper using ChromaDB with HuggingFace embeddings.
    """

    def __init__(self, collection_name: str = None, embedding_model: str = None):
        """
        Initialize the vector database.

        Args:
            collection_name: Name of the ChromaDB collection
            embedding_model: HuggingFace model name for embeddings
        """
        # Collection name
        self.collection_name = collection_name or os.getenv(
            "CHROMA_COLLECTION_NAME", "rag_documents"
        )

        # Embedding model name
        self.embedding_model_name = embedding_model or os.getenv(
            "EMBEDDING_MODEL", "sentence-transformers/all-MiniLM-L6-v2"
        )

        # Initialize ChromaDB client
        self.client = chromadb.PersistentClient(path="./chroma_db")

        # Load embedding model
        print(f"Loading embedding model: {self.embedding_model_name}")
        self.embedding_model = SentenceTransformer(self.embedding_model_name)

        # Get or create collection
        self.collection = self.client.get_or_create_collection(
            name=self.collection_name,
            metadata={"description": "RAG Document Collection",
                      "hnsw:space": "cosine",},
        )

        print(f"Vector database initialized with collection: {self.collection_name}")

    def chunk_text(self, text: str, pdf_path: str, chunk_size: int = 500, chunk_overlap: int = 50):
        """
        Text chunking using LangChain's RecursiveCharacterTextSplitter

        Args:
            text: Input text to chunk
            pdf_path: Input pdf file/document to be chunked
            chunk_size: Approximate number of characters per chunk. Default value is 500.
            chunk_overlap: Approximate number of characters permitted for overlap per chunk. Default value is 50. 

        Returns:
            List of text chunks
        """
        
        # Your implementation here
        text_splitter = RecursiveCharacterTextSplitter(
            chunk_size=chunk_size,
            chunk_overlap=chunk_overlap,
        )
        
        chunks = text_splitter.split_text(text)
        doc_id = os.path.splitext(os.path.basename(pdf_path))[0]
        chunk_data = []

        for i, chunk in enumerate(chunks):
            chunk_data.append({
                "content": chunk,
                "doc_id": doc_id,
                "chunk_id": f"{doc_id}_chunk_{i}",
                "source_file": pdf_path,                
            })

        return chunk_data
    
    def embed_documents(self, documents: List[dict]) -> List[List[float]]:
        embeddings = self.embedding_model.encode(documents, convert_to_numpy=True)
        return embeddings.tolist()

    def add_documents(self, documents: List[dict]) -> None:
        """
        Add documents to the vector database.

        Args:
            documents: List of documents
        """
        print(f"Processing {len(documents)} documents...")
        
        # Your implementation here
        collection = self.collection

        for doc in documents:
            text = doc["text"]
            pdf_path = doc["pdf_path"]

            # Convert this single PDF into chunks with metadata
            chunks = self.chunk_text(text, pdf_path)

            # Extract lists needed by Chroma
            chunk_texts = [c["content"] for c in chunks]
            chunk_ids   = [c["chunk_id"] for c in chunks]
            metadata    = [
                {
                    "doc_id": c["doc_id"],
                    "chunk_id": c["chunk_id"],
                    "source_file": c["source_file"],
                }
                for c in chunks
            ]
            embeddings = self.embedding_model.encode(chunk_texts, convert_to_numpy=True).tolist()

            # Add to the vectorstore
            collection.add(
                embeddings=embeddings,
                ids=chunk_ids,
                documents=chunk_texts,
                metadatas=metadata,
            )
        print("Documents added to vector database")

    def search(self, query: str, n_results: int = 5, threshold: float | None = None) -> Dict[str, Any]:
        """
        Search for similar documents in the vector database.

        Args:
            query: Search query
            n_results: Number of results to return

        Returns:
            Dictionary containing search results with keys: 'documents', 'metadatas', 'distances', 'ids'
        """
        # Your implementation here        
        # Embed the query
        query_embedding = self.embedding_model.encode(
            query,
            convert_to_numpy=True
        ).tolist()

        # Call Chroma’s query API
        results = self.collection.query(
            query_embeddings=[query_embedding],
            n_results=n_results,
            include=["documents", "metadatas", "distances"],
        )

        docs  = results["documents"][0]
        metas = results["metadatas"][0]
        dists = results["distances"][0]
        ids_  = results["ids"][0]

        relevant_results = {
            "documents": [],
            "metadatas": [],
            "distances": [],
            "ids": [],
        }

        for doc, meta, dist, _id in zip(docs, metas, dists, ids_):
            # Threshold check:
            if threshold is None or dist <= threshold:
                relevant_results["documents"].append(doc)
                relevant_results["metadatas"].append(meta)
                relevant_results["distances"].append(dist)
                relevant_results["ids"].append(_id)

        return relevant_results