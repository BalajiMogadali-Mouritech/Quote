// src/services/api.ts
import axios from 'axios';

const api = axios.create({ baseURL: '/api' });

// Attach JWT token to every request
api.interceptors.request.use(cfg => {
  const token = localStorage.getItem('token');
  if (token) cfg.headers!.Authorization = `Bearer ${token}`;
  return cfg;
});

// Redirect to login on 401
api.interceptors.response.use(
  res => res,
  err => {
    if (err.response?.status === 401) {
      localStorage.removeItem('token');
      localStorage.removeItem('user');
      window.location.href = '/login';
    }
    return Promise.reject(err);
  }
);

export default api;

// ── Auth ────────────────────────────────────────────────────────────────────
export const authApi = {
  login: (email: string, password: string) =>
    api.post('/auth/login', { email, password }),
};

// ── Users ───────────────────────────────────────────────────────────────────
export const usersApi = {
  getAll: () => api.get('/users'),
  create: (data: any) => api.post('/users', data),
  update: (id: number, data: any) => api.put(`/users/${id}`, data),
  toggleActive: (id: number) => api.patch(`/users/${id}/toggle-active`),
};

// ── Quotes ──────────────────────────────────────────────────────────────────
export const quotesApi = {
  getAll: () => api.get('/quotes'),
  getById: (id: number) => api.get(`/quotes/${id}`),
  create: (data: any) => api.post('/quotes', data),
  addLineItem: (id: number, data: any) => api.post(`/quotes/${id}/line-items`, data),
  removeLineItem: (quoteId: number, itemId: number) =>
    api.delete(`/quotes/${quoteId}/line-items/${itemId}`),
  createVersion: (id: number) => api.post(`/quotes/${id}/versions`),
  getVersions: (id: number) => api.get(`/quotes/${id}/versions`),
  finalize: (id: number) => api.patch(`/quotes/${id}/finalize`),
  submit: (id: number) => api.patch(`/quotes/${id}/submit`),
  approve: (id: number, data: any) => api.patch(`/quotes/${id}/approve`, data),
  exportExcel: (id: number) =>
    api.get(`/quotes/${id}/export?format=excel`, { responseType: 'blob' }),
};

// ── Customers ───────────────────────────────────────────────────────────────
export const customersApi = {
  search: (q: string) => api.get(`/customers?search=${q}`),
};

// ── Master Components ────────────────────────────────────────────────────────
export const componentsApi = {
  getAll: () => api.get('/mastercomponents'),
  create: (data: any) => api.post('/mastercomponents', data),
  update: (id: number, data: any) => api.put(`/mastercomponents/${id}`, data),
};

// ── Margins ──────────────────────────────────────────────────────────────────
export const marginApi = {
  getAll: () => api.get('/margin'),
  upsert: (data: any) => api.post('/margin', data),
  delete: (id: number) => api.delete(`/margin/${id}`),
};
