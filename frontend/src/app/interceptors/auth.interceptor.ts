import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { catchError, throwError } from 'rxjs';
import { ProblemDetailsDto } from '../models/task.models';

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const token = localStorage.getItem('task_api_token');

  const authReq = token
    ? req.clone({
        setHeaders: {
          Authorization: `Bearer ${token}`
        }
      })
    : req;

  return next(authReq).pipe(
    catchError((err: HttpErrorResponse) => {
      const problem = err.error as ProblemDetailsDto | null;
      const message =
        problem?.detail ||
        problem?.title ||
        (err.status === 401
          ? 'Unauthorized (401): Please sign in with a valid token.'
          : err.status === 403
            ? 'Forbidden (403): Admin role is required for this action.'
            : `Request failed with status ${err.status}.`);

      return throwError(() => new Error(message));
    })
  );
};