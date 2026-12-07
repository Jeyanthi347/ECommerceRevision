import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';

import { ProductService } from './product';

import {
  Product,
  CreateProduct,
  UpdateProduct
} from '../models/product.model';

describe('ProductService', () => {

  let service: ProductService;
  let httpMock: HttpTestingController;

  const apiUrl = 'https://localhost:7190/api/products';

  beforeEach(() => {

    TestBed.configureTestingModule({
      providers: [
        ProductService,
        provideHttpClient(),
        provideHttpClientTesting()
      ]
    });

    service = TestBed.inject(ProductService);
    httpMock = TestBed.inject(HttpTestingController);

  });

  afterEach(() => {
    httpMock.verify();
  });

  // Test 1: Service creation
  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  // Test 2: Get all products
  it('should retrieve all products', () => {

    const mockProducts: Product[] = [
      {
        productId: 1,
        productName: 'Dell Laptop',
        description: 'Business laptop',
        sku: 'LAP001',
        price: 55000,
        stockQuantity: 15,
        categoryId: 1,
        categoryName: 'Electronics',
        isActive: true,
        createdAt: '2026-12-07T10:00:00'
      }
    ];

    service.getAllProducts().subscribe(products => {
      expect(products).toEqual(mockProducts);
      expect(products.length).toBe(1);
    });

    const request = httpMock.expectOne(apiUrl);

    expect(request.request.method).toBe('GET');

    request.flush(mockProducts);
  });

  // Test 3: Get product by ID
  it('should retrieve a product by ID', () => {

    const mockProduct: Product = {
      productId: 1,
      productName: 'Dell Laptop',
      description: 'Business laptop',
      sku: 'LAP001',
      price: 55000,
      stockQuantity: 15,
      categoryId: 1,
      categoryName: 'Electronics',
      isActive: true,
      createdAt: '2026-12-07T10:00:00'
    };

    service.getProductById(1).subscribe(product => {
      expect(product).toEqual(mockProduct);
    });

    const request = httpMock.expectOne(`${apiUrl}/1`);

    expect(request.request.method).toBe('GET');

    request.flush(mockProduct);
  });

  // Test 4: Create product
  it('should create a new product', () => {

    const newProduct: CreateProduct = {
      productName: 'Wireless Mouse',
      description: 'Wireless optical mouse',
      sku: 'MOU001',
      price: 799,
      stockQuantity: 40,
      categoryId: 1
    };

    const mockResponse: Product = {
      productId: 2,
      productName: 'Wireless Mouse',
      description: 'Wireless optical mouse',
      sku: 'MOU001',
      price: 799,
      stockQuantity: 40,
      categoryId: 1,
      categoryName: 'Electronics',
      isActive: true,
      createdAt: '2026-12-07T10:00:00'
    };

    service.createProduct(newProduct).subscribe(product => {
      expect(product).toEqual(mockResponse);
    });

    const request = httpMock.expectOne(apiUrl);

    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual(newProduct);

    request.flush(mockResponse);
  });

  // Test 5: Update product
  it('should update an existing product', () => {

    const updatedProduct: UpdateProduct = {
      productName: 'Updated Dell Laptop',
      description: 'Updated business laptop',
      sku: 'LAP001',
      price: 60000,
      stockQuantity: 20,
      categoryId: 1,
      isActive: true
    };

    const mockResponse: Product = {
      productId: 1,
      productName: 'Updated Dell Laptop',
      description: 'Updated business laptop',
      sku: 'LAP001',
      price: 60000,
      stockQuantity: 20,
      categoryId: 1,
      categoryName: 'Electronics',
      isActive: true,
      createdAt: '2026-12-07T10:00:00'
    };

    service.updateProduct(1, updatedProduct).subscribe(product => {
      expect(product).toEqual(mockResponse);
    });

    const request = httpMock.expectOne(`${apiUrl}/1`);

    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual(updatedProduct);

    request.flush(mockResponse);
  });

  // Test 6: Delete product
  it('should delete a product', () => {

    service.deleteProduct(1).subscribe(response => {
      expect(response).toBeNull();
    });

    const request = httpMock.expectOne(`${apiUrl}/1`);

    expect(request.request.method).toBe('DELETE');

    request.flush(null);
  });

});