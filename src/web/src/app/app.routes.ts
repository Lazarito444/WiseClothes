import { Routes } from '@angular/router';
import { authGuard } from './core/auth.guard';
import { AuthPage } from './pages/auth.page';
import { CalendarPage } from './pages/calendar.page';
import { ClosetPage } from './pages/closet.page';
import { CommunityPage } from './pages/community.page';
import { OutfitsPage } from './pages/outfits.page';
import { ProfilePage } from './pages/profile.page';
import { ResetPasswordPage } from './pages/reset-password.page';
import { VerifyEmailPage } from './pages/verify-email.page';

/**
 * Top-level application routes. Everything except /login needs a session.
 */
export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'closet' },
  { path: 'login', component: AuthPage },
  { path: 'verify-email', component: VerifyEmailPage },
  { path: 'reset-password', component: ResetPasswordPage },
  { path: 'closet', component: ClosetPage, canActivate: [authGuard] },
  { path: 'outfits', component: OutfitsPage, canActivate: [authGuard] },
  { path: 'calendar', component: CalendarPage, canActivate: [authGuard] },
  { path: 'community', component: CommunityPage, canActivate: [authGuard] },
  { path: 'profile', component: ProfilePage, canActivate: [authGuard] },
  { path: '**', redirectTo: 'closet' },
];
