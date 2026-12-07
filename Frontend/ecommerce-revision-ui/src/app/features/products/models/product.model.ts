
export interface Product {
  productId: number;
  productName: string;
  description: string | null;
  sku: string;
  price: number;
  stockQuantity: number;
  categoryId: number;
  categoryName: string;
  isActive: boolean;
  createdAt: string;
}

export interface CreateProduct {
  productName: string;
  description: string | null;
  sku: string;
  price: number;
  stockQuantity: number;
  categoryId: number;
}

export interface UpdateProduct {
  productName: string;
  description: string | null;
  sku: string;
  price: number;
  stockQuantity: number;
  categoryId: number;
  isActive: boolean;
}
