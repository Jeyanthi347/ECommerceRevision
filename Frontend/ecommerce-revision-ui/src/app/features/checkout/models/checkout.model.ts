
export interface CheckoutForm {
  fullName: string;
  phoneNumber: string;
  addressLines: string[];
  city: string;
  state: string;
  postalCode: string;
  paymentMethod: string;
}

export interface DeliveryAddress {
  fullName: string;
  phoneNumber: string;
  address: string;
  city: string;
  state: string;
  postalCode: string;
}

export interface CheckoutSummary {
  totalItems: number;
  totalAmount: number;
}
