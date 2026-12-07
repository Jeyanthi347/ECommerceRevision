
import { Routes } from '@angular/router';

export const routes: Routes = [

  // Default route
  {
    path: '',
    redirectTo: 'home',
    pathMatch: 'full'
  },

  // Home
  {
    path: 'home',
    loadComponent: () =>
      import('./features/home/home')
        .then(m => m.Home)
  },

  // Category Management
  {
    path: 'categories',
    loadComponent: () =>
      import('./features/categories/components/category-list/category-list')
        .then(m => m.CategoryList)
  },

  // Product Management
  {
    path: 'products',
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
