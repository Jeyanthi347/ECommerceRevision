
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';

import { DashboardService } from './dashboard.service';
import { DashboardSummary } from '../models/dashboard.model';

import { environment } from '../../../../environments/environment';

describe('DashboardService', () => {

  let service: DashboardService;
  let httpMock: HttpTestingController;

  const apiUrl = `${environment.apiUrl}/dashboard`;

  const mockSummary: DashboardSummary = {
    totalSales: 125000,
    totalOrders: 25,
    totalProducts: 40,
    totalCustomers: 15
  };

  beforeEach(() => {

    TestBed.configureTestingModule({
      providers: [
        DashboardService,
        provideHttpClient(),
        provideHttpClientTesting()
      ]
    });

    service = TestBed.inject(DashboardService);
    httpMock = TestBed.inject(HttpTestingController);

  });

  afterEach(() => {
    httpMock.verify();
  });

  // 1. Service creation
  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  // 2. Get dashboard summary
  it('should retrieve dashboard summary from the API', () => {

    service.getSummary().subscribe(response => {
      expect(response).toEqual(mockSummary);
      expect(response.totalSales).toBe(125000);
      expect(response.totalOrders).toBe(25);
      expect(response.totalProducts).toBe(40);
      expect(response.totalCustomers).toBe(15);
    });

    const request = httpMock.expectOne(
      `${apiUrl}/summary`
    );

    expect(request.request.method).toBe('GET');

    request.flush(mockSummary);

  });

  // 3. Handle dashboard API error
  it('should return an error when the dashboard API fails', () => {

    let receivedError = false;

    service.getSummary().subscribe({
      next: () => {
        throw new Error('Expected an API error');
      },
      error: error => {
        receivedError = true;
        expect(error.status).toBe(500);
      }
    });

    const request = httpMock.expectOne(
      `${apiUrl}/summary`
    );

    request.flush(
      { message: 'Internal Server Error' },
      {
        status: 500,
        statusText: 'Server Error'
      }
    );

    expect(receivedError).toBe(true);

  });

});
