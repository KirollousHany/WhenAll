import { HttpErrorResponse } from '@angular/common/http';
import { TranslationKey } from '../i18n/translations';

interface ProblemPayload {
  code?: string;
  detail?: string;
  title?: string;
}

const CODE_TO_KEY: Record<string, TranslationKey> = {
  INVALID_CREDENTIALS: 'err.invalidCredentials',
  EMAIL_ALREADY_EXISTS: 'err.emailExists',
  ACCOUNT_NOT_FOUND: 'err.accountNotFound',
  FORBIDDEN: 'err.forbidden',
  TOO_MANY_REQUESTS: 'err.tooManyRequests'
};

const DETAIL_TO_KEY: Record<string, TranslationKey> = {
  'Invalid email or password.': 'err.invalidCredentials',
  'An account with this email already exists.': 'err.emailExists',
  'Account not found.': 'err.accountNotFound',
  'Please enter a valid email address.': 'auth.errEmailInvalid',
  'Password must be between 8 and 128 characters.': 'auth.errPasswordMin',
  'Display name must be between 2 and 60 characters.': 'auth.errNameRequired',
  'You do not have permission to access this room.': 'err.forbidden',
  'Room not found.': 'err.roomNotFound',
  'This room has expired and was deleted.': 'err.roomNotFound',
  'Daily end time must be after start time.': 'err.invalidWindow',
  'You can have at most 50 active rooms at a time.': 'err.maxRooms',
  'Missing participant edit key.': 'err.invalidEditKey',
  'Invalid participant edit key.': 'err.invalidEditKey',
  "This room's results have already been revealed and responses are locked.": 'err.roomLocked',
  'Results are locked until you reveal them.': 'err.resultsLocked',
  'This room is already full.': 'err.roomFull',
  'All friend spots are filled. Waiting for the host to submit.': 'err.roomFull'
};

export interface ResolvedApiError {
  key: TranslationKey | null;
  fallbackText: string | null;
}

// Adapter/Mapper pattern: translates RFC 7807 ProblemDetails errors into reactive i18n keys
// so visible error banners automatically switch between English and Arabic when toggled.
export function resolveApiError(err: HttpErrorResponse): ResolvedApiError {
  if (err.status === 0) {
    return { key: 'err.network', fallbackText: null };
  }

  if (err.status === 429) {
    return { key: 'err.tooManyRequests', fallbackText: null };
  }

  const payload = err.error as ProblemPayload | null;

  if (payload?.code && CODE_TO_KEY[payload.code]) {
    return { key: CODE_TO_KEY[payload.code], fallbackText: null };
  }

  const detail = payload?.detail?.trim();
  if (detail && DETAIL_TO_KEY[detail]) {
    return { key: DETAIL_TO_KEY[detail], fallbackText: null };
  }

  if (err.status === 401) {
    return { key: 'err.invalidCredentials', fallbackText: null };
  }

  if (err.status === 403) {
    return { key: 'err.forbidden', fallbackText: null };
  }

  if (err.status === 409 && detail?.toLowerCase().includes('email')) {
    return { key: 'err.emailExists', fallbackText: null };
  }

  if (err.status === 404 && detail?.toLowerCase().includes('room')) {
    return { key: 'err.roomNotFound', fallbackText: null };
  }

  if (detail?.toLowerCase().includes('duplicate participant')) {
    return { key: 'err.duplicateParticipant', fallbackText: null };
  }

  if (err.status === 409 && detail?.toLowerCase().includes('already submitted')) {
    return { key: 'err.alreadySubmitted', fallbackText: null };
  }

  if (err.status === 409 && detail?.toLowerCase().includes('already joined')) {
    return { key: 'err.nameAlreadyTaken', fallbackText: null };
  }

  if (err.status === 409 && detail?.toLowerCase().includes('full')) {
    return { key: 'err.roomFull', fallbackText: null };
  }

  if (detail) {
    return { key: null, fallbackText: detail };
  }

  return { key: 'common.genericError', fallbackText: null };
}
