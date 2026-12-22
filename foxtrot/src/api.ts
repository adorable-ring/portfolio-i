const API_BASE = import.meta.env.VITE_API_BASE ?? 'http://localhost:8080/api';

export async function createReview(review: Review): Promise<Review> {
  const res = await fetch(`${API_BASE}/reviews`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(review)
  });
  if (!res.ok) throw new Error('Failed to create review');
  return res.json();
}