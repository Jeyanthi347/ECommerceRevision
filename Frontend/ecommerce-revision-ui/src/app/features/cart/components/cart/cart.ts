
import {
  Component,
  OnInit,
  inject,
  ChangeDetectorRef
} from '@angular/core';

import { CurrencyPipe } from '@angular/common';
import { RouterLink } from '@angular/router';

import { CartService } from '../../services/cart';
import { Cart, CartItem } from '../../models/cart.model';

@Component({
  selector: 'app-cart',
  imports: [CurrencyPipe, RouterLink],
  templateUrl: './cart.html',
  styleUrl: './cart.css'
})
export class CartComponent implements OnInit {

  private readonly cartService = inject(CartService);
  private readonly cdr = inject(ChangeDetectorRef);

  cart: Cart | null = null;

  isLoading = false;
  isUpdating = false;

  errorMessage = '';
  successMessage = '';

  ngOnInit(): void {
    this.loadCart();
  }

  // Load customer's cart
  loadCart(): void {
    this.isLoading = true;
    this.errorMessage = '';

    this.cartService.getCart().subscribe({
      next: (response) => {
        this.cart = response;
        this.isLoading = false;
        this.cdr.markForCheck();
      },
      error: (error) => {
        console.error('Error loading cart:', error);
        this.errorMessage = 'Unable to load your cart. Please try again.';
        this.isLoading = false;
        this.cdr.markForCheck();
      }
    });
  }

  // Increase product quantity
  increaseQuantity(item: CartItem): void {
    if (item.quantity >= 100) return;

    this.updateQuantity(item, item.quantity + 1);
  }

  // Decrease product quantity
  decreaseQuantity(item: CartItem): void {
    if (item.quantity <= 1) return;

    this.updateQuantity(item, item.quantity - 1);
  }

  // Update quantity through API
  updateQuantity(item: CartItem, quantity: number): void {
    this.isUpdating = true;
    this.errorMessage = '';

    this.cartService.updateCartItem(item.productId, { quantity }).subscribe({
      next: (response) => {
        this.cart = response;
        this.isUpdating = false;
        this.cdr.markForCheck();
      },
      error: (error) => {
        console.error('Error updating cart:', error);
        this.errorMessage = error.error?.message ||
          'Unable to update product quantity.';
        this.isUpdating = false;
        this.cdr.markForCheck();
      }
    });
  }

  // Remove product from cart
  removeItem(item: CartItem): void {
    this.errorMessage = '';

    this.cartService.removeCartItem(item.productId).subscribe({
      next: (response) => {
        this.cart = response;
        this.successMessage = `${item.productName} removed from cart.`;
        this.cdr.markForCheck();
      },
      error: (error) => {
        console.error('Error removing cart item:', error);
        this.errorMessage = 'Unable to remove this product.';
        this.cdr.markForCheck();
      }
    });
  }

  // Check whether cart is empty
  get isCartEmpty(): boolean {
    return !this.cart || this.cart.items.length === 0;
  }
}
