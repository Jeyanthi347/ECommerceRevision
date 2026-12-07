
import { TestBed } from '@angular/core/testing';
import {
  provideHttpClient
} from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';

import { CategoryService } from './category';

import {
  Category,
  CreateCategory,
  UpdateCategory
} from '../models/category.model';

describe('CategoryService', () => {

  let service: CategoryService;
  let httpMock: HttpTestingController;

  const apiUrl = 'https://localhost:7190/api/categories';

  beforeEach(() => {

    TestBed.configureTestingModule({
      providers: [
        CategoryService,
        provideHttpClient(),
        provideHttpClientTesting()
      ]
    });

    service = TestBed.inject(CategoryService);
    httpMock = TestBed.inject(HttpTestingController);

  });

  afterEach(() => {
    httpMock.verify();
  });

  // Test 1: Service creation
  it('should be created', () => {

    expect(service).toBeTruthy();

  });

  // Test 2: Get all categories
  it('should retrieve all categories', () => {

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

    service.getAllCategories().subscribe(categories => {

      expect(categories).toEqual(mockCategories);
      expect(categories.length).toBe(2);

    });

    const request = httpMock.expectOne(apiUrl);

    expect(request.request.method).toBe('GET');

    request.flush(mockCategories);

  });

  // Test 3: Get category by ID
  it('should retrieve a category by ID', () => {

    const mockCategory: Category = {
      categoryId: 1,
      categoryName: 'Electronics',
      description: 'Electronic products'
    };

    service.getCategoryById(1).subscribe(category => {

      expect(category).toEqual(mockCategory);

    });

    const request = httpMock.expectOne(`${apiUrl}/1`);

    expect(request.request.method).toBe('GET');

    request.flush(mockCategory);

  });

  // Test 4: Create category
  it('should create a new category', () => {

    const newCategory: CreateCategory = {
      categoryName: 'Books',
      description: 'Books and educational materials'
    };

    const mockResponse: Category = {
      categoryId: 3,
      categoryName: 'Books',
      description: 'Books and educational materials'
    };

    service.createCategory(newCategory).subscribe(category => {

      expect(category).toEqual(mockResponse);

    });

    const request = httpMock.expectOne(apiUrl);

    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual(newCategory);

    request.flush(mockResponse);

  });

  // Test 5: Update category
  it('should update an existing category', () => {

    const updatedCategory: UpdateCategory = {
      categoryName: 'Updated Electronics',
      description: 'Updated electronic products'
    };

    const mockResponse: Category = {
      categoryId: 1,
      categoryName: 'Updated Electronics',
      description: 'Updated electronic products'
    };

    service.updateCategory(1, updatedCategory).subscribe(category => {

      expect(category).toEqual(mockResponse);

    });

    const request = httpMock.expectOne(`${apiUrl}/1`);

    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual(updatedCategory);

    request.flush(mockResponse);

  });

  // Test 6: Delete category
  it('should delete a category', () => {

    service.deleteCategory(1).subscribe(response => {

      expect(response).toBeNull();

    });

    const request = httpMock.expectOne(`${apiUrl}/1`);

    expect(request.request.method).toBe('DELETE');

    request.flush(null);

  });

});
