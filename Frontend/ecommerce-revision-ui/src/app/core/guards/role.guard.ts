
import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';

import { AuthService } from '../../features/auth/services/auth.service';

export const roleGuard: CanActivateFn = (route) => {

  const authService = inject(AuthService);
  const router = inject(Router);

  const requiredRole = route.data['role'] as string;

  if (!authService.isAuthenticated()) {
    return router.createUrlTree(['/login']);
  }

  if (authService.hasRole(requiredRole)) {
    return true;
  }

  // Redirect users to their own portal
  if (authService.hasRole('Admin')) {
    return router.createUrlTree(['/admin/dashboard']);
  }

  if (authService.hasRole('Customer')) {
    return router.createUrlTree(['/customer/home']);
  }

  authService.logout();

  return router.createUrlTree(['/login']);
};
