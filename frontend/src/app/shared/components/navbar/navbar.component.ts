import { Component, inject, signal } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { AuthService } from '../../../core/auth/auth.service';
import { TranslationService } from '../../../core/i18n/translation.service';
import { ConfirmModalComponent } from '../confirm-modal/confirm-modal.component';
import { IconComponent } from '../icon/icon.component';

@Component({
  selector: 'app-navbar',
  imports: [RouterLink, RouterLinkActive, IconComponent, ConfirmModalComponent],
  templateUrl: './navbar.component.html',
  styleUrl: './navbar.component.css'
})
export class NavbarComponent {
  readonly auth = inject(AuthService);
  readonly i18n = inject(TranslationService);

  readonly confirmLogoutOpen = signal(false);

  confirmLogout(): void {
    this.confirmLogoutOpen.set(false);
    this.auth.logout();
  }
}
