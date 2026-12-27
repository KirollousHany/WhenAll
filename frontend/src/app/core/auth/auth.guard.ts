import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from './auth.service';

export const authGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  const router = inject(Router);

  if (auth.isAuthenticated() && !auth.isSessionExpired()) {
    return true;
  }

  if (auth.isSessionExpired()) {
    auth.handleExpiredSession();
  }
  return router.createUrlTree(['/login']);
};

export const guestOnlyGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  const router = inject(Router);

  if (auth.isAuthenticated() && !auth.isSessionExpired()) {
    return router.createUrlTree(['/rooms']);
  }
  return true;
};
