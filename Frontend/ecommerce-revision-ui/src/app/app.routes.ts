
import { Routes } from '@angular/router';

import { authGuard } from './core/guards/auth.guard';
import { roleGuard } from './core/guards/role.guard';

export const routes: Routes = [

  // Default route
  {
    path: '',
    redirectTo: 'home',
    pathMatch: 'full'
  },

  // Public Home
  {
    path: 'home',
    loadComponent: () =>
      import('./features/home/home')
        .then(m => m.Home)
  },

  // Login
  {
    path: 'login',
    loadComponent: () =>
      import('./features/auth/components/login/login')
        .then(m => m.Login)
  },

  // Registration
  {
    path: 'register',
    loadComponent: () =>
      import('./features/auth/components/register/register')
        .then(m => m.Register)
  },

  // Admin Portal
  {
    path: 'admin',
    canActivate: [authGuard, roleGuard],
    data: { role: 'Admin' },
    children: [

      {
        path: '',
        redirectTo: 'dashboard',
        pathMatch: 'full'
      },

      {
        path: 'dashboard',
        loadComponent: () =>
          import('./features/admin/components/dashboard/dashboard')
            .then(m => m.Dashboard)
      },

      {
        path: 'categories',
        loadComponent: () =>
          import('./features/categories/components/category-list/category-list')
            .then(m => m.CategoryList)
      },

      {
        path: 'products',
        loadComponent: () =>
          import('./features/products/components/product-list/product-list')
            .then(m => m.ProductList)
      }
    ]
  },

  // Customer Portal
  {
    path: 'customer',
    canActivate: [authGuard, roleGuard],
    data: { role: 'Customer' },
    children: [

      {
        path: '',
        redirectTo: 'home',
        pathMatch: 'full'
      },

      {
        path: 'home',
        loadComponent: () =>
          import('./features/customer/components/home/home')
            .then(m => m.CustomerHome)
      },

      // Shopping Cart
      {
        path: 'cart',
        loadComponent: () =>
          import('./features/cart/components/cart/cart')
            .then(m => m.CartComponent)
      }
    ]
  },

  // Existing Category route
  {
    path: 'categories',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./features/categories/components/category-list/category-list')
        .then(m => m.CategoryList)
  },

  // Existing Product route
  {
    path: 'products',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./features/products/components/product-list/product-list')
        .then(m => m.ProductList)
  },

  // Unknown routes
  {
    path: '**',
    redirectTo: 'home'
  }

];
