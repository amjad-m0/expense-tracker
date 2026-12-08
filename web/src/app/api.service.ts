import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';

export interface Category { id: number; name: string; }
export interface Tx {
  id: number; description: string; amount: number; date: string;
  type: 'Expense' | 'Income'; categoryId: number; category: string;
}
export interface TxInput {
  description: string; amount: number; date: string; type: 0 | 1; categoryId: number;
}
export interface Summary {
  month: string; income: number; expenses: number; balance: number;
  byCategory: { categoryId: number; category: string; total: number }[];
}

@Injectable({ providedIn: 'root' })
export class ApiService {
  private http = inject(HttpClient);

  categories() { return this.http.get<Category[]>('/api/categories'); }

  transactions(month: string, categoryId?: number) {
    let params = new HttpParams().set('month', month);
    if (categoryId) params = params.set('categoryId', categoryId);
    return this.http.get<Tx[]>('/api/transactions', { params });
  }

  summary(month: string) {
    return this.http.get<Summary>('/api/summary', { params: { month } });
  }

  add(input: TxInput) { return this.http.post<Tx>('/api/transactions', input); }

  remove(id: number) { return this.http.delete<void>(`/api/transactions/${id}`); }
}
