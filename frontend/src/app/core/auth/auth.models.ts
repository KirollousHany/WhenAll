export interface UserProfile {
  id: number;
  displayName: string;
  email: string;
  createdAtUtc: string;
}

export interface AuthResponse {
  token: string;
  expiresAtUtc: string;
  user: UserProfile;
}

export interface LoginRequest {
  email: string;
  password: string;
}

export interface RegisterRequest {
  displayName: string;
  email: string;
  password: string;
}

export interface StoredSession {
  token: string;
  expiresAtUtc: string;
  user: UserProfile;
}
