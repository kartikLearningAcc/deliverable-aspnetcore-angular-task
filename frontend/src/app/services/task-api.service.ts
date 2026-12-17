import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, tap } from 'rxjs';
import {
  CategoryDto,
  CreateOrUpdateTaskRequest,
  PagedResult,
  TaskDto,
  TaskStatusValue
} from '../models/task.models';

@Injectable({
  providedIn: 'root'
})
export class TaskApiService {
  private readonly http = inject(HttpClient);
  private readonly apiBase = 'http://localhost:5000/api';

  login(username: string, role: 'Admin' | 'User'): Observable<{ token: string }> {
    return this.http
      .post<{ token: string }>(`${this.apiBase}/auth/token`, { username, role })
      .pipe(
        tap((res) => {
          localStorage.setItem('task_api_token', res.token);
          localStorage.setItem('task_api_role', role);
          localStorage.setItem('task_api_user', username);
        })
      );
  }

  logout(): void {
    localStorage.removeItem('task_api_token');
    localStorage.removeItem('task_api_role');
    localStorage.removeItem('task_api_user');
  }

  getStoredToken(): string | null {
    return localStorage.getItem('task_api_token');
  }

  getStoredRole(): string {
    return localStorage.getItem('task_api_role') ?? 'None';
  }

  getCategories(): Observable<CategoryDto[]> {
    return this.http.get<CategoryDto[]>(`${this.apiBase}/categories`);
  }

  getTasks(
    statusFilter: '' | TaskStatusValue,
    page: number,
    pageSize: number
  ): Observable<PagedResult<TaskDto>> {
    let params = new HttpParams()
      .set('page', page)
      .set('pageSize', pageSize);

    if (statusFilter !== '') {
      params = params.set('status', statusFilter);
    }

    return this.http.get<PagedResult<TaskDto>>(`${this.apiBase}/tasks`, { params });
  }

  createTask(payload: CreateOrUpdateTaskRequest): Observable<TaskDto> {
    return this.http.post<TaskDto>(`${this.apiBase}/tasks`, payload);
  }

  updateTask(id: number, payload: CreateOrUpdateTaskRequest): Observable<TaskDto> {
    return this.http.put<TaskDto>(`${this.apiBase}/tasks/${id}`, payload);
  }

  deleteTask(id: number): Observable<unknown> {
    return this.http.delete(`${this.apiBase}/tasks/${id}`);
  }
}