
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

import {
  Cart,
  AddToCart,
  UpdateCartItem
} from '../models/cart.model';

import { environment } from '../../../../environments/environment';

@Injectable({
  providedIn: 'root'
})
export class CartService {

  private readonly http = inject(HttpClient);

  private readonly apiUrl = `${environment.apiUrl}/cart`;

  // Get the logged-in customer's cart
  getCart(): Observable<Cart> {
    return this.http.get<Cart>(this.apiUrl);
  }

  // Add a product to the cart
  addToCart(data: AddToCart): Observable<Cart> {
    return this.http.post<Cart>(`${this.apiUrl}/items`, data);
  }

  // Update product quantity
  updateCartItem(
    productId: number,
    data: UpdateCartItem
  ): Observable<Cart> {
    return this.http.put<Cart>(
      `${this.apiUrl}/items/${productId}`,
      data
    );
  }

  // Remove a product from the cart
  removeCartItem(productId: number): Observable<Cart> {
    return this.http.delete<Cart>(
      `${this.apiUrl}/items/${productId}`
    );
  }
}
