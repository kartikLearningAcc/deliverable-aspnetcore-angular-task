import { CommonModule } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import {
  CategoryDto,
  CreateOrUpdateTaskRequest,
  TaskDto,
  TaskStatusValue,
  statusNameToCode
} from './models/task.models';
import { TaskApiService } from './services/task-api.service';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [CommonModule, FormsModule, ReactiveFormsModule],
  templateUrl: './app.html',
  styleUrl: './app.css'
})
export class App implements OnInit {
  private readonly api = inject(TaskApiService);
  private readonly fb = inject(FormBuilder);

  // Auth & UI Signals
  readonly username = signal<string>(localStorage.getItem('task_api_user') ?? 'kartik');
  readonly selectedLoginRole = signal<'Admin' | 'User'>('Admin');
  readonly activeRole = signal<string>(this.api.getStoredRole());
  readonly isAuthenticated = computed(() => Boolean(this.api.getStoredToken()));

  // Data & Paging Signals
  readonly tasks = signal<TaskDto[]>([]);
  readonly categories = signal<CategoryDto[]>([]);
  readonly totalCount = signal<number>(0);
  readonly page = signal<number>(1);
  readonly pageSize = signal<number>(5);
  readonly statusFilter = signal<'' | TaskStatusValue>('');
  readonly editingTaskId = signal<number | null>(null);

  // Feedback Signals
  readonly loading = signal<boolean>(false);
  readonly errorMessage = signal<string | null>(null);
  readonly statusBanner = signal<string | null>(null);

  readonly totalPages = computed(() =>
    Math.max(1, Math.ceil(this.totalCount() / this.pageSize()))
  );

  readonly taskForm = this.fb.nonNullable.group({
    title: ['', [Validators.required, Validators.maxLength(200)]],
    description: [''],
    status: [0 as TaskStatusValue, [Validators.required]],
    categoryId: [1, [Validators.required, Validators.min(1)]]
  });

  ngOnInit(): void {
    if (this.isAuthenticated()) {
      this.loadCategories();
      this.loadTasks();
    }
  }

  login(): void {
    this.clearMessages();
    this.loading.set(true);

    this.api.login(this.username(), this.selectedLoginRole()).subscribe({
      next: () => {
        this.activeRole.set(this.api.getStoredRole());
        this.statusBanner.set(`Signed in as ${this.username()} (${this.activeRole()}).`);
        this.loadCategories();
        this.loadTasks();
      },
      error: (err: Error) => {
        this.loading.set(false);
        this.errorMessage.set(err.message);
      }
    });
  }

  logout(): void {
    this.api.logout();
    this.activeRole.set('None');
    this.tasks.set([]);
    this.totalCount.set(0);
    this.cancelEdit();
    this.statusBanner.set('Signed out. Protected endpoints will return 401.');
  }

  loadCategories(): void {
    this.api.getCategories().subscribe({
      next: (cats) => {
        this.categories.set(cats);
        if (cats.length > 0 && !this.taskForm.controls.categoryId.value) {
          this.taskForm.patchValue({ categoryId: cats[0].id });
        }
      },
      error: (err: Error) => this.errorMessage.set(err.message)
    });
  }

  loadTasks(): void {
    this.clearMessages();
    this.loading.set(true);

    this.api
      .getTasks(this.statusFilter(), this.page(), this.pageSize())
      .subscribe({
        next: (res) => {
          this.tasks.set(res.items);
          this.totalCount.set(res.totalCount);
          this.loading.set(false);
        },
        error: (err: Error) => {
          this.loading.set(false);
          this.errorMessage.set(err.message);
        }
      });
  }

  onFilterChange(value: string): void {
    this.statusFilter.set(value === '' ? '' : (Number(value) as TaskStatusValue));
    this.page.set(1);
    this.loadTasks();
  }

  goToPage(nextPage: number): void {
    if (nextPage < 1 || nextPage > this.totalPages()) return;
    this.page.set(nextPage);
    this.loadTasks();
  }

  submitTask(): void {
    this.clearMessages();
    if (this.taskForm.invalid) {
      this.taskForm.markAllAsTouched();
      this.errorMessage.set('Please provide a valid title and category.');
      return;
    }

    const raw = this.taskForm.getRawValue();
    const payload: CreateOrUpdateTaskRequest = {
      title: raw.title.trim(),
      description: raw.description?.trim() ? raw.description.trim() : null,
      status: Number(raw.status) as TaskStatusValue,
      categoryId: Number(raw.categoryId)
    };

    this.loading.set(true);
    const editId = this.editingTaskId();

    if (editId !== null) {
      this.api.updateTask(editId, payload).subscribe({
        next: () => {
          this.statusBanner.set(`Task #${editId} updated.`);
          this.cancelEdit();
          this.loadTasks();
        },
        error: (err: Error) => {
          this.loading.set(false);
          this.errorMessage.set(err.message);
        }
      });
    } else {
      this.api.createTask(payload).subscribe({
        next: () => {
          this.statusBanner.set('Task created.');
          this.resetForm();
          this.page.set(1);
          this.loadTasks();
        },
        error: (err: Error) => {
          this.loading.set(false);
          this.errorMessage.set(err.message);
        }
      });
    }
  }

  startEdit(task: TaskDto): void {
    this.clearMessages();
    this.editingTaskId.set(task.id);
    this.taskForm.setValue({
      title: task.title,
      description: task.description ?? '',
      status: statusNameToCode(task.status),
      categoryId: task.categoryId
    });
  }

  cancelEdit(): void {
    this.editingTaskId.set(null);
    this.resetForm();
  }

  deleteTask(task: TaskDto): void {
    this.clearMessages();
    this.loading.set(true);

    this.api.deleteTask(task.id).subscribe({
      next: () => {
        this.statusBanner.set(`Deleted task "${task.title}".`);
        this.loadTasks();
      },
      error: (err: Error) => {
        this.loading.set(false);
        this.errorMessage.set(err.message);
      }
    });
  }

  private resetForm(): void {
    const defaultCategoryId = this.categories()[0]?.id ?? 1;
    this.taskForm.reset({
      title: '',
      description: '',
      status: 0,
      categoryId: defaultCategoryId
    });
  }

  private clearMessages(): void {
    this.errorMessage.set(null);
    this.statusBanner.set(null);
  }
}