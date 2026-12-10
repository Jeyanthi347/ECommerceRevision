
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { OrderService } from '../../orders/services/order';

import {
  Order,
  CheckoutRequest
} from '../../orders/models/order.model';

import {
  CheckoutForm,
  CheckoutSummary
} from '../models/checkout.model';

@Injectable({
  providedIn: 'root'
})
export class CheckoutService {

  private readonly orderService = inject(OrderService);

  // Convert checkout form data into backend request
  createCheckoutRequest(form: CheckoutForm): CheckoutRequest {

    const deliveryAddress = [
      form.fullName,
      form.phoneNumber,
      ...form.addressLines,
      form.city,
      form.state,
      form.postalCode
    ]
      .filter(value => value.trim() !== '')
      .join(', ');

    return {
      deliveryAddress,
      paymentMethod: form.paymentMethod
    };
  }

  // Calculate cart summary
  getCheckoutSummary(
    totalItems: number,
    totalAmount: number
  ): CheckoutSummary {

    return {
      totalItems,
      totalAmount
    };
  }

  // Submit checkout request through OrderService
  placeOrder(data: CheckoutRequest): Observable<Order> {
    return this.orderService.checkout(data);
  }

}
