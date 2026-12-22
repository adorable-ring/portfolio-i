export interface Review {
  id?: number;
  item: string;
  user: string;
  rating: number; // 1.0 - 5.0 (decimals allowed)
  description: string;
}