
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, tap } from 'rxjs';

import { AuthResponse } from '../models/auth-response.model';
import { RegisterRequest } from '../models/register-request.model';
import { LoginRequest } from '../models/login-request.model';
import { environment } from '../../../../environments/environment';

@Injectable({
  providedIn: 'root'
})
export class AuthService {

  private http = inject(HttpClient);

  //private apiUrl = 'http://localhost:5100/api/auth';
  private readonly apiUrl = `${environment.apiUrl}/auth`;

  private readonly TOKEN_KEY = 'trendora_token';
  private readonly USER_KEY = 'trendora_user';
  private readonly ROLES_KEY = 'trendora_roles';

  // Customer Registration
  register(request: RegisterRequest): Observable<AuthResponse> {
    return this.http.post<AuthResponse>(
      `${this.apiUrl}/register`,
      request
    ).pipe(
      tap(response => this.saveAuthData(response))
    );
  }

  // User Login
  login(request: LoginRequest): Observable<AuthResponse> {
    return this.http.post<AuthResponse>(
      `${this.apiUrl}/login`,
      request
    ).pipe(
      tap(response => this.saveAuthData(response))
    );
  }

  // Store authentication details
  private saveAuthData(response: AuthResponse): void {
    sessionStorage.setItem(this.TOKEN_KEY, response.accessToken);
    sessionStorage.setItem(this.USER_KEY, JSON.stringify({
      userId: response.userId,
      fullName: response.fullName,
      email: response.email
    }));
    sessionStorage.setItem(this.ROLES_KEY, JSON.stringify(response.roles));
  }

  // Get JWT token
  getToken(): string | null {
    return sessionStorage.getItem(this.TOKEN_KEY);
  }

  // Get logged-in user details
  getUser(): { userId: string; fullName: string; email: string } | null {
    const user = sessionStorage.getItem(this.USER_KEY);

    return user ? JSON.parse(user) : null;
  }

  // Get user roles
  getRoles(): string[] {
    const roles = sessionStorage.getItem(this.ROLES_KEY);

    return roles ? JSON.parse(roles) : [];
  }

  // Check whether user is authenticated
  isAuthenticated(): boolean {
    return !!this.getToken();
  }

  // Check user role
  hasRole(role: string): boolean {
    return this.getRoles().includes(role);
  }

  // Clear authentication details
  logout(): void {
    sessionStorage.removeItem(this.TOKEN_KEY);
    sessionStorage.removeItem(this.USER_KEY);
    sessionStorage.removeItem(this.ROLES_KEY);
  }
}
