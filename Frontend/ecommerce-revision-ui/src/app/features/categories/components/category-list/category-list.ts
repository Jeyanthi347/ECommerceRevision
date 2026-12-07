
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

@Component({
  selector: 'app-category-list',
  imports: [CategoryForm],
  templateUrl: './category-list.html',
  styleUrl: './category-list.css',
})
export class CategoryList implements OnInit {

  private readonly categoryService = inject(CategoryService);
  private readonly cdr = inject(ChangeDetectorRef);

  categories: Category[] = [];

  isLoading = false;
  errorMessage = '';

  showCategoryForm = false;

  // Selected category for editing
  selectedCategory: Category | null = null;

  ngOnInit(): void {
    this.loadCategories();
  }

  // Load all categories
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
        },
        error: (error) => {
          console.error('Error loading categories:', error);
          this.errorMessage = 'Unable to load categories.';
        }
      });
  }

  // Open form for creating a category
  openCategoryForm(): void {
    this.selectedCategory = null;
    this.showCategoryForm = true;
  }

  // Open form for editing a category
  editCategory(category: Category): void {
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

  // Delete category
  deleteCategory(category: Category): void {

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

          // Immediately remove deleted category from the UI
          this.categories = this.categories.filter(
            item => item.categoryId !== category.categoryId
          );

          // Update the total category count and table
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
