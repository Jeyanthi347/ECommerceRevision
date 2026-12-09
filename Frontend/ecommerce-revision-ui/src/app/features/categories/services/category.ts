
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';

import {
  Category,
  CreateCategory,
  UpdateCategory
} from '../models/category.model';

@Injectable({
  providedIn: 'root'
})
export class CategoryService {

  private readonly http = inject(HttpClient);

  // Backend API URL
  private readonly apiUrl = `${environment.apiUrl}/categories`;

  // Get all categories
  getAllCategories(): Observable<Category[]> {
    return this.http.get<Category[]>(this.apiUrl);
  }

  // Get category by ID
  getCategoryById(id: number): Observable<Category> {
    return this.http.get<Category>(
      `${this.apiUrl}/${id}`
    );
  }

  // Create a new category
  createCategory(category: CreateCategory): Observable<Category> {
    return this.http.post<Category>(
      this.apiUrl,
      category
    );
  }

  // Update an existing category
  updateCategory(
    id: number,
    category: UpdateCategory
  ): Observable<Category> {
    return this.http.put<Category>(
      `${this.apiUrl}/${id}`,
      category
    );
  }

  // Delete a category
  deleteCategory(id: number): Observable<void> {
    return this.http.delete<void>(
      `${this.apiUrl}/${id}`
    );
  }
}
