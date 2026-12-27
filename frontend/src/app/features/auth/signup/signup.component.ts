import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../../core/auth/auth.service';
import { TranslationService } from '../../../core/i18n/translation.service';
import { ResolvedApiError, resolveApiError } from '../../../core/ui/api-error.util';
import { ToastService } from '../../../core/ui/toast.service';
import { IconComponent } from '../../../shared/components/icon/icon.component';

@Component({
  selector: 'app-signup',
  imports: [ReactiveFormsModule, RouterLink, IconComponent],
  templateUrl: './signup.component.html'
})
export class SignupComponent {
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);
  readonly i18n = inject(TranslationService);

  readonly showPassword = signal(false);
  readonly isSubmitting = signal(false);
  private readonly apiError = signal<ResolvedApiError | null>(null);

  // Derived signal: updates the displayed error live if the user switches EN <-> AR.
  readonly errorMessage = computed(() => {
    const err = this.apiError();
    if (!err) return null;
    return err.key ? this.i18n.t(err.key) : err.fallbackText;
  });

  readonly form = this.fb.nonNullable.group({
    displayName: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(60)]],
    email: ['', [Validators.required, Validators.email, Validators.maxLength(254)]],
    password: ['', [Validators.required, Validators.minLength(8), Validators.maxLength(128)]]
  });

  submit(): void {
    this.apiError.set(null);
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.isSubmitting.set(true);
    this.auth.register(this.form.getRawValue()).subscribe({
      next: (res) => {
        this.isSubmitting.set(false);
        this.toast.success(this.i18n.t('auth.accountCreatedToast', { name: res.user.displayName }));
        this.router.navigateByUrl('/rooms');
      },
      error: (err: HttpErrorResponse) => {
        this.isSubmitting.set(false);
        this.apiError.set(resolveApiError(err));
      }
    });
  }
}
