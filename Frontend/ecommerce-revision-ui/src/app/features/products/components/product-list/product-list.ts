
import {
  Component,
  OnInit,
  inject,
  ChangeDetectorRef
} from '@angular/core';

import { CurrencyPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { finalize } from 'rxjs';

import { ProductService } from '../../services/product';
import { Product } from '../../models/product.model';

import { CategoryService } from '../../../categories/services/category';
import { Category } from '../../../categories/models/category.model';

import { ProductForm } from '../product-form/product-form';
import { AuthService } from '../../../auth/services/auth.service';
import { CartService } from '../../../cart/services/cart';

@Component({
  selector: 'app-product-list',
  imports: [
    ProductForm,
    FormsModule,
    CurrencyPipe
  ],
  templateUrl: './product-list.html',
  styleUrl: './product-list.css',
})
export class ProductList implements OnInit {

  private readonly productService = inject(ProductService);
  private readonly categoryService = inject(CategoryService);
  private readonly authService = inject(AuthService);
  private readonly cartService = inject(CartService);
  private readonly cdr = inject(ChangeDetectorRef);

  products: Product[] = [];
  categories: Category[] = [];

  isLoading = false;
  isAddingToCart = false;

  errorMessage = '';
  successMessage = '';

  showProductForm = false;
  selectedProduct: Product | null = null;

  // Check logged-in user's role
  get isAdmin(): boolean {
    return this.authService.hasRole('Admin');
  }

  get isCustomer(): boolean {
    return this.authService.hasRole('Customer');
  }

  // Search and filter properties
  searchTerm = '';
  selectedCategoryId = 0;
  minPrice: number | null = null;
  maxPrice: number | null = null;

  // Sorting properties
  sortBy = 'name';
  sortOrder = 'asc';

  // Pagination properties
  pageNumber = 1;
  pageSize = 10;
  totalRecords = 0;
  totalPages = 0;
  hasPreviousPage = false;
  hasNextPage = false;

  ngOnInit(): void {
    this.loadCategories();
    this.loadProducts();
  }

  // Load products from backend
  loadProducts(): void {

    this.isLoading = true;
    this.errorMessage = '';

    const searchRequest = {
      searchTerm: this.searchTerm,
      categoryId: this.selectedCategoryId || undefined,
      minPrice: this.minPrice ?? undefined,
      maxPrice: this.maxPrice ?? undefined,
      sortBy: this.sortBy,
      sortOrder: this.sortOrder,
      pageNumber: this.pageNumber,
      pageSize: this.pageSize
    };

    this.productService.searchProducts(searchRequest)
      .pipe(
        finalize(() => {
          this.isLoading = false;
          this.cdr.markForCheck();
        })
      )
      .subscribe({
        next: (response) => {

          this.products = response.products;

          this.pageNumber = response.pageNumber;
          this.pageSize = response.pageSize;
          this.totalRecords = response.totalRecords;
          this.totalPages = response.totalPages;

          this.hasPreviousPage = response.hasPreviousPage;
          this.hasNextPage = response.hasNextPage;

          this.cdr.markForCheck();
        },

        error: (error) => {

          console.error('Error loading products:', error);

          this.errorMessage =
            'Unable to load products. Please try again.';

          this.cdr.markForCheck();
        }
      });
  }

  // Load categories
  loadCategories(): void {

    this.categoryService.getAllCategories()
      .subscribe({
        next: (data) => {
          this.categories = data;
          this.cdr.markForCheck();
        },

        error: (error) => {
          console.error('Error loading categories:', error);
        }
      });
  }

  // Search products
  onSearchChange(): void {
    this.pageNumber = 1;
    this.loadProducts();
  }

  // Filter by category
  onCategoryChange(): void {
    this.pageNumber = 1;
    this.loadProducts();
  }

  // Filter by price
  onPriceFilterChange(): void {
    this.pageNumber = 1;
    this.loadProducts();
  }

  // Sort products
  onSortChange(): void {
    this.pageNumber = 1;
    this.loadProducts();
  }

  // Change page
  goToPage(page: number): void {

    if (page < 1 || page > this.totalPages) {
      return;
    }

    this.pageNumber = page;
    this.loadProducts();
  }

  // Change page size
  onPageSizeChange(): void {
    this.pageNumber = 1;
    this.loadProducts();
  }

  // Active product count on current page
  getActiveProductCount(): number {
    return this.products.filter(
      product => product.isActive
    ).length;
  }

  // Out of stock count on current page
  getOutOfStockCount(): number {
    return this.products.filter(
      product => product.stockQuantity === 0
    ).length;
  }

  // Open product form - Admin only
  openProductForm(): void {

    if (!this.isAdmin) {
      return;
    }

    this.selectedProduct = null;
    this.showProductForm = true;
  }

  // Edit product - Admin only
  editProduct(product: Product): void {

    if (!this.isAdmin) {
      return;
    }

    this.selectedProduct = product;
    this.showProductForm = true;
  }

  // Close product form
  closeProductForm(): void {
    this.showProductForm = false;
    this.selectedProduct = null;
  }

  // Refresh after saving product
  onProductSaved(): void {
    this.closeProductForm();
    this.loadProducts();
  }

  // Delete product - Admin only
  deleteProduct(product: Product): void {

    if (!this.isAdmin) {
      return;
    }

    const confirmed = window.confirm(
      `Are you sure you want to delete "${product.productName}"?`
    );

    if (!confirmed) {
      return;
    }

    this.errorMessage = '';

    this.productService.deleteProduct(product.productId)
      .subscribe({
        next: () => {
          this.loadProducts();
        },

        error: (error) => {

          console.error('Error deleting product:', error);

          this.errorMessage =
            error.error?.message ||
            'Unable to delete product. Please try again.';

          this.cdr.markForCheck();
        }
      });
  }

  // Add product to cart - Customer only
  addToCart(product: Product): void {

    if (!this.isCustomer || product.stockQuantity <= 0 || this.isAddingToCart) {
      return;
    }

    this.errorMessage = '';
    this.successMessage = '';
    this.isAddingToCart = true;

    this.cartService.addToCart({
      productId: product.productId,
      quantity: 1
    }).subscribe({

      next: () => {

        this.successMessage =
          `${product.productName} added to your cart successfully.`;

        this.isAddingToCart = false;
        this.cdr.markForCheck();
      },

      error: (error) => {

        console.error('Error adding product to cart:', error);

        this.errorMessage =
          error.error?.message ||
          'Unable to add this product to your cart. Please try again.';

        this.isAddingToCart = false;
        this.cdr.markForCheck();
      }

    });
  }
}
