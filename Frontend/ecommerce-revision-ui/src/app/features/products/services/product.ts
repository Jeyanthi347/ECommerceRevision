
import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';

import {
  Product,
  CreateProduct,
  UpdateProduct,
  ProductSearchRequest,
  ProductPagedResponse
} from '../models/product.model';

@Injectable({
  providedIn: 'root'
})
export class ProductService {

  private readonly http = inject(HttpClient);

  // Backend API URL
  private readonly apiUrl = `${environment.apiUrl}/products`;

  // Get all products
  getAllProducts(): Observable<Product[]> {
    return this.http.get<Product[]>(this.apiUrl);
  }

  // Get product by ID
  getProductById(id: number): Observable<Product> {
    return this.http.get<Product>(
      `${this.apiUrl}/${id}`
    );
  }

  // Search, filter, sort and paginate products
  searchProducts(
    searchRequest: ProductSearchRequest
  ): Observable<ProductPagedResponse> {

    let params = new HttpParams();

    if (searchRequest.searchTerm?.trim()) {
      params = params.set(
        'searchTerm',
        searchRequest.searchTerm.trim()
      );
    }

    if (searchRequest.categoryId) {
      params = params.set(
        'categoryId',
        searchRequest.categoryId
      );
    }

    if (searchRequest.minPrice !== undefined) {
      params = params.set(
        'minPrice',
        searchRequest.minPrice
      );
    }

    if (searchRequest.maxPrice !== undefined) {
      params = params.set(
        'maxPrice',
        searchRequest.maxPrice
      );
    }

    if (searchRequest.sortBy) {
      params = params.set(
        'sortBy',
        searchRequest.sortBy
      );
    }

    if (searchRequest.sortOrder) {
      params = params.set(
        'sortOrder',
        searchRequest.sortOrder
      );
    }

    params = params
      .set('pageNumber', searchRequest.pageNumber)
      .set('pageSize', searchRequest.pageSize);

    return this.http.get<ProductPagedResponse>(
      `${this.apiUrl}/search`,
      { params }
    );
  }

  // Create a new product
  createProduct(product: CreateProduct): Observable<Product> {
    return this.http.post<Product>(
      this.apiUrl,
      product
    );
  }

  // Update an existing product
  updateProduct(
    id: number,
    product: UpdateProduct
  ): Observable<Product> {
    return this.http.put<Product>(
      `${this.apiUrl}/${id}`,
      product
    );
  }

  // Delete a product
  deleteProduct(id: number): Observable<void> {
    return this.http.delete<void>(
      `${this.apiUrl}/${id}`
    );
  }
}
