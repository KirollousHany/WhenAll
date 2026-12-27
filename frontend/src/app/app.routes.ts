import { Routes } from '@angular/router';
import { authGuard, guestOnlyGuard } from './core/auth/auth.guard';

export const routes: Routes = [
  {
    path: '',
    loadComponent: () =>
      import('./features/landing/landing.component').then((m) => m.LandingComponent)
  },
  {
    path: 'login',
    canActivate: [guestOnlyGuard],
    loadComponent: () =>
      import('./features/auth/login/login.component').then((m) => m.LoginComponent)
  },
  {
    path: 'signup',
    canActivate: [guestOnlyGuard],
    loadComponent: () =>
      import('./features/auth/signup/signup.component').then((m) => m.SignupComponent)
  },
  {
    path: 'rooms',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./features/host/my-rooms/my-rooms.component').then((m) => m.MyRoomsComponent)
  },
  {
    path: 'rooms/new',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./features/host/create-room/create-room.component').then((m) => m.CreateRoomComponent)
  },
  {
    path: 'rooms/:id',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./features/host/room-detail/room-detail.component').then((m) => m.RoomDetailComponent)
  },
  {
    path: 'rooms/:id/availability',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./features/host/host-availability/host-availability.component').then(
        (m) => m.HostAvailabilityComponent
      )
  },
  {
    path: 'r/:token',
    loadComponent: () =>
      import('./features/participant/public-room/public-room.component').then(
        (m) => m.PublicRoomComponent
      )
  },
  {
    path: '**',
    redirectTo: ''
  }
];
