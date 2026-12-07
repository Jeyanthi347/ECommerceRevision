
export interface Category {
  categoryId: number;
  categoryName: string;
  description: string | null;
}

export interface CreateCategory {
  categoryName: string;
  description: string | null;
}

export interface UpdateCategory {
  categoryName: string;
  description: string | null;
}
