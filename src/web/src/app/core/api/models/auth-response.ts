import { UserProfile } from './user-profile';
/**
 * Token pair returned by auth endpoints.
 */
export interface AuthResponse {
  accessToken: string;
  refreshToken: string;
  expiresAtUtc: string;
  user: UserProfile;
}
