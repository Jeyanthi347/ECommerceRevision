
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
  private readonly cdr = inject(ChangeDetectorRef);

  products: Product[] = [];
  categories: Category[] = [];

  isLoading = false;
  errorMessage = '';

  showProductForm = false;
  selectedProduct: Product | null = null;

  searchTerm = '';
  selectedCategoryId = 0;

  ngOnInit(): void {
    this.loadCategories();
    this.loadProducts();
  }

  // Load products
  loadProducts(): void {

    this.isLoading = true;
    this.errorMessage = '';

    this.productService.getAllProducts()
      .pipe(
        finalize(() => {
          this.isLoading = false;
          this.cdr.markForCheck();
        })
      )
      .subscribe({
        next: (data) => {
          this.products = data;
        },
        error: (error) => {
          console.error('Error loading products:', error);
          this.errorMessage = 'Unable to load products.';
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

  // Filter products
  get filteredProducts(): Product[] {

    const search = this.searchTerm.trim().toLowerCase();

    return this.products.filter(product => {

      const matchesSearch =
        product.productName.toLowerCase().includes(search) ||
        product.sku.toLowerCase().includes(search) ||
        product.categoryName.toLowerCase().includes(search);

      const matchesCategory =
        this.selectedCategoryId === 0 ||
        product.categoryId === this.selectedCategoryId;

      return matchesSearch && matchesCategory;
    });
  }

  // Total active products
  getActiveProductCount(): number {
    return this.products.filter(product => product.isActive).length;
  }

  // Total out of stock products
  getOutOfStockCount(): number {
    return this.products.filter(
      product => product.stockQuantity === 0
    ).length;
  }

  // Open create form
  openProductForm(): void {
    this.selectedProduct = null;
    this.showProductForm = true;
  }

  // Open edit form
  editProduct(product: Product): void {
    this.selectedProduct = product;
    this.showProductForm = true;
  }

  // Close form
  closeProductForm(): void {
    this.showProductForm = false;
    this.selectedProduct = null;
  }

  // Refresh after saving
  onProductSaved(): void {
    this.closeProductForm();
    this.loadProducts();
  }

  // Delete product
  deleteProduct(product: Product): void {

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

          this.products = this.products.filter(
            item => item.productId !== product.productId
          );

          this.cdr.markForCheck();
        },
        error: (error) => {

          console.error('Error deleting product:', error);

          this.errorMessage =
            error.error?.message || 'Unable to delete product. Please try again.';

          this.cdr.markForCheck();
        }
      });
  }
}
