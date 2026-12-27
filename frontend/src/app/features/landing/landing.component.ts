import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { TranslationService } from '../../core/i18n/translation.service';
import { IconComponent } from '../../shared/components/icon/icon.component';

@Component({
  selector: 'app-landing',
  imports: [RouterLink, IconComponent],
  templateUrl: './landing.component.html',
  styleUrl: './landing.component.css'
})
export class LandingComponent {
  readonly auth = inject(AuthService);
  readonly i18n = inject(TranslationService);

  protected readonly previewHours = [
    { label: '5', active: true, edge: 'start' },
    { label: '6', active: true, edge: 'mid' },
    { label: '7', active: true, edge: 'end' },
    { label: '8', active: false, edge: '' },
    { label: '9', active: false, edge: '' },
    { label: '10', active: false, edge: '' },
    { label: '11', active: false, edge: '' }
  ];
}
