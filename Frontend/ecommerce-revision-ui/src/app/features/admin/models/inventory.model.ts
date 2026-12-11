
export interface Inventory {
  inventoryId: number;
  productId: number;
  productName: string;
  sku: string;
  availableStock: number;
  reorderLevel: number;
  lastUpdated: string;
  isLowStock: boolean;
  isOutOfStock: boolean;
}

export interface StockAdjustmentRequest {
  quantity: number;
  reason: string;
}
