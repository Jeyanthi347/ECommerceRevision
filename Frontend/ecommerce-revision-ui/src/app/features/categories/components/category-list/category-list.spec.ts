
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';

import { CategoryList } from './category-list';
import { CategoryService } from '../../services/category';
import { AuthService } from '../../../auth/services/auth.service';
import { Category } from '../../models/category.model';

describe('CategoryList', () => {

  let component: CategoryList;
  let fixture: ComponentFixture<CategoryList>;

  let categoryService: {
    getAllCategories: ReturnType<typeof vi.fn>;
    deleteCategory: ReturnType<typeof vi.fn>;
  };

  let authService: {
    hasRole: ReturnType<typeof vi.fn>;
  };

  const mockCategories: Category[] = [
    {
      categoryId: 1,
      categoryName: 'Electronics',
      description: 'Electronic products'
    },
    {
      categoryId: 2,
      categoryName: 'Fashion',
      description: 'Fashion products'
    }
  ];

  beforeEach(async () => {

    vi.restoreAllMocks();

    categoryService = {
      getAllCategories: vi.fn(),
      deleteCategory: vi.fn()
    };

    authService = {
      hasRole: vi.fn().mockReturnValue(false)
    };

    categoryService.getAllCategories.mockReturnValue(
      of(mockCategories)
    );

    categoryService.deleteCategory.mockReturnValue(
      of(void 0)
    );

    await TestBed.configureTestingModule({
      imports: [CategoryList],
      providers: [
        {
          provide: CategoryService,
          useValue: categoryService
        },
        {
          provide: AuthService,
          useValue: authService
        }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(CategoryList);
    component = fixture.componentInstance;

    fixture.detectChanges();
  });

  // 1. Component creation
  it('should create the component', () => {

    expect(component).toBeTruthy();

  });

  // 2. Load categories
  it('should load categories when component initializes', () => {

    expect(categoryService.getAllCategories).toHaveBeenCalled();
    expect(component.categories).toEqual(mockCategories);
    expect(component.isLoading).toBe(false);

  });

  // 3. Display categories
  it('should display category names in the template', () => {

    const compiled = fixture.nativeElement as HTMLElement;

    expect(compiled.textContent).toContain('Electronics');
    expect(compiled.textContent).toContain('Fashion');

  });

  // 4. Identify Admin role
  it('should identify an Admin user', () => {

    authService.hasRole.mockReturnValue(true);

    expect(component.isAdmin).toBe(true);
    expect(authService.hasRole).toHaveBeenCalledWith('Admin');

  });

  // 5. Identify non-Admin user
  it('should return false when the user is not an Admin', () => {

    authService.hasRole.mockReturnValue(false);

    expect(component.isAdmin).toBe(false);

  });

  // 6. Open Add Category form as Admin
  it('should open the form for adding a category as Admin', () => {

    authService.hasRole.mockReturnValue(true);

    component.openCategoryForm();

    expect(component.showCategoryForm).toBe(true);
    expect(component.selectedCategory).toBeNull();

  });

  // 7. Prevent Customer from opening Add Category form
  it('should not open the form for a non-Admin user', () => {

    authService.hasRole.mockReturnValue(false);

    component.openCategoryForm();

    expect(component.showCategoryForm).toBe(false);
    expect(component.selectedCategory).toBeNull();

  });

  // 8. Open Edit Category form as Admin
  it('should open the form for editing a category as Admin', () => {

    authService.hasRole.mockReturnValue(true);

    const category = mockCategories[0];

    component.editCategory(category);

    expect(component.showCategoryForm).toBe(true);
    expect(component.selectedCategory).toEqual(category);

  });

  // 9. Prevent Customer from editing categories
  it('should not allow a non-Admin user to edit a category', () => {

    authService.hasRole.mockReturnValue(false);

    component.editCategory(mockCategories[0]);

    expect(component.showCategoryForm).toBe(false);
    expect(component.selectedCategory).toBeNull();

  });

  // 10. Close category form
  it('should close the category form', () => {

    component.showCategoryForm = true;
    component.selectedCategory = mockCategories[0];

    component.closeCategoryForm();

    expect(component.showCategoryForm).toBe(false);
    expect(component.selectedCategory).toBeNull();

  });

  // 11. Refresh categories after saving
  it('should reload categories after a category is saved', () => {

    component.showCategoryForm = true;
    component.selectedCategory = mockCategories[0];

    const previousCallCount =
      categoryService.getAllCategories.mock.calls.length;

    component.onCategorySaved();

    expect(component.showCategoryForm).toBe(false);
    expect(component.selectedCategory).toBeNull();

    expect(categoryService.getAllCategories).toHaveBeenCalledTimes(
      previousCallCount + 1
    );

    expect(component.categories).toEqual(mockCategories);

  });

  // 12. Delete category successfully as Admin
  it('should remove a category after successful deletion by Admin', () => {

    authService.hasRole.mockReturnValue(true);

    vi.spyOn(window, 'confirm').mockReturnValue(true);

    categoryService.deleteCategory.mockReturnValue(
      of(void 0)
    );

    component.deleteCategory(mockCategories[0]);

    expect(categoryService.deleteCategory).toHaveBeenCalledWith(1);

    expect(component.categories).toEqual([
      mockCategories[1]
    ]);

  });

  // 13. Cancel category deletion
  it('should not delete a category when deletion is cancelled', () => {

    authService.hasRole.mockReturnValue(true);

    vi.spyOn(window, 'confirm').mockReturnValue(false);

    component.deleteCategory(mockCategories[0]);

    expect(categoryService.deleteCategory).not.toHaveBeenCalled();
    expect(component.categories).toEqual(mockCategories);

  });

  // 14. Prevent Customer from deleting categories
  it('should not allow a non-Admin user to delete a category', () => {

    authService.hasRole.mockReturnValue(false);

    component.deleteCategory(mockCategories[0]);

    expect(categoryService.deleteCategory).not.toHaveBeenCalled();
    expect(component.categories).toEqual(mockCategories);

  });

  // 15. Handle category deletion error
  it('should display an error when category deletion fails', () => {

    authService.hasRole.mockReturnValue(true);

    vi.spyOn(window, 'confirm').mockReturnValue(true);

    categoryService.deleteCategory.mockReturnValue(
      throwError(() => ({
        status: 500
      }))
    );

    component.deleteCategory(mockCategories[0]);

    expect(component.categories).toEqual(mockCategories);

    expect(component.errorMessage).toBe(
      'Unable to delete category. Please try again.'
    );

  });

  // 16. Handle category deletion conflict
  it('should display a conflict message when products are associated with the category', () => {

    authService.hasRole.mockReturnValue(true);

    vi.spyOn(window, 'confirm').mockReturnValue(true);

    categoryService.deleteCategory.mockReturnValue(
      throwError(() => ({
        status: 409
      }))
    );

    component.deleteCategory(mockCategories[0]);

    expect(component.errorMessage).toBe(
      'Cannot delete this category because products are associated with it.'
    );

    expect(component.categories).toEqual(mockCategories);

  });

  // 17. Clear previous error before deleting
  it('should clear the previous error message before deletion', () => {

    authService.hasRole.mockReturnValue(true);

    vi.spyOn(window, 'confirm').mockReturnValue(true);

    categoryService.deleteCategory.mockReturnValue(
      of(void 0)
    );

    component.errorMessage = 'Previous error';

    component.deleteCategory(mockCategories[0]);

    expect(component.errorMessage).toBe('');

  });

  // 18. Handle category loading error
  it('should display an error when loading categories fails', () => {

    categoryService.getAllCategories.mockReturnValue(
      throwError(() => new Error('Server error'))
    );

    component.loadCategories();

    expect(component.errorMessage).toBe(
      'Unable to load categories.'
    );

    expect(component.isLoading).toBe(false);

  });

  // 19. Clear previous error when loading categories
  it('should clear the previous error message when loading categories', () => {

    component.errorMessage = 'Previous error';

    component.loadCategories();

    expect(component.errorMessage).toBe('');

  });

});
