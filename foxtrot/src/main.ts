import './style.css'

import App from './App';
import './styles.css';

ReactDOM.createRoot(document.getElementById('root')!).render(
  <React.StrictMode>
    <App />
  </React.StrictMode>
);

type Review = {
  user: string;
  item: string;
  rating: number;
  description: string;
};

type ReviewFormDeps = {
  users: string[];
  items: string[];
  onCreated: (r: Review) => void;
};

let user: string | undefined;
let item: string | undefined;
let rating: number | undefined;
let description: string = '';

const reviewForm = ({ users, items, onCreated }: ReviewFormDeps): void => {
  const form = document.getElementById('review-form') as HTMLFormElement | null;
  if (!form) return;

  const userSelect = form.querySelector<HTMLSelectElement>('select[name="user"]');
  const itemSelect = form.querySelector<HTMLSelectElement>('select[name="item"]');
  const ratingInput = form.querySelector<HTMLInputElement>('input[name="rating"]');
  const descriptionInput = form.querySelector<HTMLTextAreaElement>('textarea[name="description"]');

  const submit = async (e: Event): Promise<void> => {
    e.preventDefault();

    if (userSelect) user = String(userSelect.value) || undefined;
    if (itemSelect) item = String(itemSelect.value) || undefined;
    if (ratingInput) rating = Number(ratingInput.value) || undefined;
    if (descriptionInput) description = descriptionInput.value || '';

    if (!user || !item) return;

    const review = await createReview({ user, item, rating, description });
    onCreated(review);

    rating;
    description = '';

    if (ratingInput) ratingInput.value = String(rating);
    if (descriptionInput) descriptionInput.value = '';
  };

  form.addEventListener('submit', (e: Event) => {
    void submit(e);
  });
};

const output = document.getElementById('output');

reviewForm({
  users: ['Alpha', 'Bravo', 'Charlie', 'Delta', 'Echo'],
  items: ['Jasmine', 'Osmanthus', 'Chrsanthemum', 'Matcha'],
  onCreated: (review) => {
    if (output) {
      output.textContent = JSON.stringify(review, null, 2);
    }
  },
});
