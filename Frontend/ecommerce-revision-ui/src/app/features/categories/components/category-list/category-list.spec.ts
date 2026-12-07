
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';

import { CategoryList } from './category-list';
import { CategoryService } from '../../services/category';
import { Category } from '../../models/category.model';

describe('CategoryList', () => {

  let component: CategoryList;
  let fixture: ComponentFixture<CategoryList>;

  let categoryService: {
    getAllCategories: ReturnType<typeof vi.fn>;
    deleteCategory: ReturnType<typeof vi.fn>;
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

    categoryService = {
      getAllCategories: vi.fn(),
      deleteCategory: vi.fn()
    };

    categoryService.getAllCategories.mockReturnValue(
      of(mockCategories)
    );

    await TestBed.configureTestingModule({
      imports: [CategoryList],
      providers: [
        {
          provide: CategoryService,
          useValue: categoryService
        }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(CategoryList);
    component = fixture.componentInstance;

    fixture.detectChanges();
  });

  // Test 1: Component creation
  it('should create the component', () => {
    expect(component).toBeTruthy();
  });

  // Test 2: Load categories
  it('should load categories when component initializes', () => {
    expect(categoryService.getAllCategories).toHaveBeenCalled();
    expect(component.categories).toEqual(mockCategories);
  });

  // Test 3: Display categories
  it('should display category names in the template', () => {
    const compiled = fixture.nativeElement as HTMLElement;

    expect(compiled.textContent).toContain('Electronics');
    expect(compiled.textContent).toContain('Fashion');
  });

  // Test 4: Open Add Category form
  it('should open the form for adding a category', () => {
    component.openCategoryForm();

    expect(component.showCategoryForm).toBe(true);
    expect(component.selectedCategory).toBeNull();
  });

  // Test 5: Open Edit Category form
  it('should open the form for editing a category', () => {
    const category = mockCategories[0];

    component.editCategory(category);

    expect(component.showCategoryForm).toBe(true);
    expect(component.selectedCategory).toEqual(category);
  });

  // Test 6: Delete category
  it('should remove a category after successful deletion', () => {

    vi.spyOn(window, 'confirm').mockReturnValue(true);

    categoryService.deleteCategory.mockReturnValue(of(void 0));

    component.deleteCategory(mockCategories[0]);

    expect(categoryService.deleteCategory).toHaveBeenCalledWith(1);

    expect(component.categories).toEqual([
      mockCategories[1]
    ]);
  });

  // Test 7: Keep categories unchanged when deletion fails
  it('should keep categories unchanged when deletion fails', () => {

    vi.spyOn(window, 'confirm').mockReturnValue(true);

    categoryService.deleteCategory.mockReturnValue(
      throwError(() => ({ status: 500 }))
    );

    component.deleteCategory(mockCategories[0]);

    expect(component.categories).toEqual(mockCategories);
    expect(component.errorMessage).toBe(
      'Unable to delete category. Please try again.'
    );
  });

});

