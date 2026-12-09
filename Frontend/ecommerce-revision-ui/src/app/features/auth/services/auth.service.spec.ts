
import { TestBed } from '@angular/core/testing';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';

import { AuthService } from './auth.service';
import { AuthResponse } from '../models/auth-response.model';
import { environment } from '../../../../environments/environment';

describe('AuthService', () => {

  let service: AuthService;
  let httpMock: HttpTestingController;

  const apiUrl = `${environment.apiUrl}/auth`;

  const mockResponse: AuthResponse = {
    userId: 'user-123',
    fullName: 'Test User',
    email: 'test@trendora.com',
    accessToken: 'test-jwt-token',
    expiresAt: '2026-12-08T22:00:00Z',
    roles: ['Customer']
  };

  beforeEach(() => {

    // Reset the previous TestBed configuration
    TestBed.resetTestingModule();

    TestBed.configureTestingModule({
      providers: [
        AuthService,
        provideHttpClient(),
        provideHttpClientTesting()
      ]
    });

    service = TestBed.inject(AuthService);
    httpMock = TestBed.inject(HttpTestingController);

    sessionStorage.clear();
  });

  afterEach(() => {
    httpMock.verify();
    sessionStorage.clear();
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('should register a customer successfully', () => {

    const request = {
      fullName: 'Test User',
      email: 'test@trendora.com',
      password: 'Trendora@123'
    };

    service.register(request).subscribe(response => {
      expect(response).toEqual(mockResponse);
      expect(service.getToken()).toBe('test-jwt-token');
    });

    const req = httpMock.expectOne(`${apiUrl}/register`);

    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(request);

    req.flush(mockResponse);
  });

  it('should login successfully', () => {

    const request = {
      email: 'test@trendora.com',
      password: 'Trendora@123'
    };

    service.login(request).subscribe(response => {
      expect(response).toEqual(mockResponse);
    });

    const req = httpMock.expectOne(`${apiUrl}/login`);

    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(request);

    req.flush(mockResponse);

    expect(service.getToken()).toBe('test-jwt-token');
  });

  it('should store user details after login', () => {

    service.login({
      email: 'test@trendora.com',
      password: 'Trendora@123'
    }).subscribe();

    const req = httpMock.expectOne(`${apiUrl}/login`);

    req.flush(mockResponse);

    expect(service.getUser()).toEqual({
      userId: 'user-123',
      fullName: 'Test User',
      email: 'test@trendora.com'
    });
  });

  it('should return user roles', () => {

    sessionStorage.setItem(
      'trendora_roles',
      JSON.stringify(['Admin'])
    );

    expect(service.getRoles()).toEqual(['Admin']);
  });

  it('should check whether the user has a role', () => {

    sessionStorage.setItem(
      'trendora_roles',
      JSON.stringify(['Customer'])
    );

    expect(service.hasRole('Customer')).toBe(true);
    expect(service.hasRole('Admin')).toBe(false);
  });

  it('should check authentication status', () => {

    expect(service.isAuthenticated()).toBe(false);

    sessionStorage.setItem(
      'trendora_token',
      'test-jwt-token'
    );

    expect(service.isAuthenticated()).toBe(true);
  });

  it('should clear authentication details during logout', () => {

    sessionStorage.setItem(
      'trendora_token',
      'test-jwt-token'
    );

    sessionStorage.setItem(
      'trendora_user',
      JSON.stringify({
        userId: 'user-123',
        fullName: 'Test User',
        email: 'test@trendora.com'
      })
    );

    sessionStorage.setItem(
      'trendora_roles',
      JSON.stringify(['Customer'])
    );

    service.logout();

    expect(service.getToken()).toBeNull();
    expect(service.getUser()).toBeNull();
    expect(service.getRoles()).toEqual([]);
    expect(service.isAuthenticated()).toBe(false);
  });
});
