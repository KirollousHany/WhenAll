import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { AuthService } from './auth.service';

// Interceptor / Chain-of-Responsibility pattern: centralizes expired-session 401 handling.
export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthService);

  return next(req).pipe(
    catchError((err: HttpErrorResponse) => {
      const isAuthEntry =
        req.url.endsWith('/api/auth/login') || req.url.endsWith('/api/auth/register');

      if (err.status === 401 && !isAuthEntry && auth.isAuthenticated()) {
        auth.handleExpiredSession();
      }
      return throwError(() => err);
    })
  );
};
