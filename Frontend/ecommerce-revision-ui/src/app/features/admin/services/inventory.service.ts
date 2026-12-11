
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

import { environment } from '../../../../environments/environment';

import {
  Inventory,
  StockAdjustmentRequest
} from '../models/inventory.model';

@Injectable({
  providedIn: 'root'
})
export class InventoryService {

  private readonly http = inject(HttpClient);

  private readonly apiUrl = `${environment.apiUrl}/inventory`;

  // Get all inventory records.
  getAll(): Observable<Inventory[]> {
    return this.http.get<Inventory[]>(this.apiUrl);
  }

  // Get inventory by inventory ID.
  getById(id: number): Observable<Inventory> {
    return this.http.get<Inventory>(`${this.apiUrl}/${id}`);
  }

  // Get low-stock products.
  getLowStock(): Observable<Inventory[]> {
    return this.http.get<Inventory[]>(
      `${this.apiUrl}/low-stock`
    );
  }

  // Get out-of-stock products.
  getOutOfStock(): Observable<Inventory[]> {
    return this.http.get<Inventory[]>(
      `${this.apiUrl}/out-of-stock`
    );
  }

  // Adjust stock using product ID.
  adjustStock(
    productId: number,
    request: StockAdjustmentRequest
  ): Observable<Inventory> {

    return this.http.put<Inventory>(
      `${this.apiUrl}/${productId}/adjust-stock`,
      request
    );
  }
}
