export type TaskStatusValue = 0 | 1 | 2; // 0 = Todo, 1 = InProgress, 2 = Done

export interface CategoryDto {
  id: number;
  name: string;
}

export interface TaskDto {
  id: number;
  title: string;
  description?: string | null;
  status: string; // 'Todo' | 'InProgress' | 'Done'
  categoryId: number;
  categoryName: string;
  createdAtUtc: string;
}

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
}

export interface CreateOrUpdateTaskRequest {
  title: string;
  description?: string | null;
  status: TaskStatusValue;
  categoryId: number;
}

export interface ProblemDetailsDto {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
}

export function statusNameToCode(status: string): TaskStatusValue {
  switch (status) {
    case 'InProgress':
      return 1;
    case 'Done':
      return 2;
    default:
      return 0;
  }
}