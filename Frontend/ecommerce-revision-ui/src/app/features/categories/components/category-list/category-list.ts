import {
  Component,
  OnInit,
  inject,
  ChangeDetectorRef
} from '@angular/core';

import { finalize } from 'rxjs';

import { CategoryService } from '../../services/category';
import { Category } from '../../models/category.model';
import { CategoryForm } from '../category-form/category-form';
import { AuthService } from '../../../auth/services/auth.service';

@Component({
  selector: 'app-category-list',
  imports: [CategoryForm],
  templateUrl: './category-list.html',
  styleUrl: './category-list.css',
})
export class CategoryList implements OnInit {

  private readonly categoryService = inject(CategoryService);
  private readonly authService = inject(AuthService);
  private readonly cdr = inject(ChangeDetectorRef);

  categories: Category[] = [];

  // Stores the text entered in the search box
  searchTerm = '';

  isLoading = false;
  errorMessage = '';

  showCategoryForm = false;

  selectedCategory: Category | null = null;

  // Check whether the logged-in user is an Admin
  get isAdmin(): boolean {
    return this.authService.hasRole('Admin');
  }

  // Filter categories based on the search text
  get filteredCategories(): Category[] {

    const searchText = this.searchTerm.trim().toLowerCase();

    // Show all categories when the search box is empty
    if (!searchText) {
      return this.categories;
    }

    return this.categories.filter(category =>
      category.categoryName.toLowerCase().includes(searchText) ||
      (category.description ?? '').toLowerCase().includes(searchText)
    );
  }

  ngOnInit(): void {
    this.loadCategories();
  }

  // Handle text entered in the search box
  onSearch(event: Event): void {
    const input = event.target as HTMLInputElement;

    this.searchTerm = input.value;
  }

  // Load categories for both Admin and Customer
  loadCategories(): void {

    this.isLoading = true;
    this.errorMessage = '';

    this.categoryService.getAllCategories()
      .pipe(
        finalize(() => {
          this.isLoading = false;
          this.cdr.markForCheck();
        })
      )
      .subscribe({
        next: (data) => {
          this.categories = data;
          this.cdr.markForCheck();
        },
        error: (error) => {
          console.error('Error loading categories:', error);
          this.errorMessage = 'Unable to load categories.';
          this.cdr.markForCheck();
        }
      });
  }

  // Open form for creating a category - Admin only
  openCategoryForm(): void {
    if (!this.isAdmin) return;

    this.selectedCategory = null;
    this.showCategoryForm = true;
  }

  // Open form for editing a category - Admin only
  editCategory(category: Category): void {
    if (!this.isAdmin) return;

    this.selectedCategory = category;
    this.showCategoryForm = true;
  }

  // Close category form
  closeCategoryForm(): void {
    this.showCategoryForm = false;
    this.selectedCategory = null;
  }

  // Refresh categories after saving
  onCategorySaved(): void {
    this.closeCategoryForm();
    this.loadCategories();
  }

  // Delete category - Admin only
  deleteCategory(category: Category): void {

    if (!this.isAdmin) return;

    const confirmed = window.confirm(
      `Are you sure you want to delete "${category.categoryName}"?`
    );

    if (!confirmed) {
      return;
    }

    this.errorMessage = '';

    this.categoryService.deleteCategory(category.categoryId)
      .subscribe({
        next: () => {

          this.categories = this.categories.filter(
            item => item.categoryId !== category.categoryId
          );

          this.cdr.markForCheck();
        },
        error: (error) => {

          console.error('Error deleting category:', error);

          this.errorMessage =
            error.status === 409
              ? 'Cannot delete this category because products are associated with it.'
              : 'Unable to delete category. Please try again.';

          this.cdr.markForCheck();
        }
      });
  }
}