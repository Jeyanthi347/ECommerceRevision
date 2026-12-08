
import { TestBed } from '@angular/core/testing';
import { HttpClient } from '@angular/common/http';

import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';

import {
  provideHttpClient,
  withInterceptors
} from '@angular/common/http';

import { AuthService } from '../../features/auth/services/auth.service';
import { authInterceptor } from './auth.interceptor';

describe('AuthInterceptor', () => {

  let http: HttpClient;
  let httpMock: HttpTestingController;

  let authService: {
    getToken: ReturnType<typeof vi.fn>;
  };

  beforeEach(() => {

    authService = {
      getToken: vi.fn()
    };

    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(
          withInterceptors([authInterceptor])
        ),

        provideHttpClientTesting(),

        {
          provide: AuthService,
          useValue: authService
        }
      ]
    });

    http = TestBed.inject(HttpClient);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should attach JWT token to HTTP requests', () => {

    authService.getToken.mockReturnValue('test-jwt-token');

    http.get('/api/products').subscribe();

    const request = httpMock.expectOne('/api/products');

    expect(
      request.request.headers.get('Authorization')
    ).toBe('Bearer test-jwt-token');

    request.flush([]);
  });

  it('should not attach Authorization header when token is missing', () => {

    authService.getToken.mockReturnValue(null);

    http.get('/api/products').subscribe();

    const request = httpMock.expectOne('/api/products');

    expect(
      request.request.headers.has('Authorization')
    ).toBe(false);

    request.flush([]);
  });

});
