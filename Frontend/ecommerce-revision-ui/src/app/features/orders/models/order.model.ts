
export interface OrderItem {
  orderItemId: number;
  productId: number;
  productName: string;
  sku: string;
  quantity: number;
  unitPrice: number;
  subTotal: number;
}

export interface Order {
  orderId: number;
  orderDate: string;
  totalAmount: number;
  orderStatus: string;
  deliveryAddress: string;
  paymentMethod: string;
  paymentStatus: string;
  items: OrderItem[];
}

export interface CheckoutRequest {
  deliveryAddress: string;
  paymentMethod: string;
}

export interface UpdateOrderStatus {
  orderStatus: string;
}
