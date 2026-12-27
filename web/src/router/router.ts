import { createRouter, createWebHashHistory, createWebHistory } from 'vue-router';

// components
import Home from '@/modules/Home/Home.vue';

import PrivacyPolicy from '@/modules/Legal/PrivacyPolicy.vue';
import TermsOfService from '@/modules/Legal/TermsOfService.vue';

import NotFound from '@/components/NotFound.vue';
import { useAuthStore } from '@/modules/Auth/auth.store';
import { refreshSession } from '@/services/axiosInstance';
import { isModuleAllowed } from '@/router/moduleAccess';
import toast from '@/services/toast';

import { useUIStore } from '@/stores/ui.store';

import { routes as authRoutes } from '@/modules/Auth/auth.routes';
import { routes as dofusRoutes } from '@/modules/Dofus/dofus.routes';
import { routes as riotRoutes } from '@/modules/Riot/riot.routes';
import { routes as adminRoutes } from '@/modules/Admin/admin.routes';
import { routes as eliteDangerousRoutes } from '@/modules/EliteDangerous/elitedangerous.routes';
import { routes as palworldRoutes } from '@/modules/Palworld/palworld.routes';
import { routes as temtemRoutes } from '@/modules/Temtem/temtem.routes';
import { routes as translationRoutes } from '@/modules/Translation/translation.routes';
import { routes as bourseRoutes } from '@/modules/Bourse/bourse.routes';
import { routes as healthRoutes } from '@/modules/Health/health.routes';
import { routes as todolistRoutes } from '@/modules/Todolist/todolist.routes';
import { routes as overlayRoutes } from '@/modules/Core/Overlay/overlay.routes';

const isElectron = navigator.userAgent.includes('Electron')

//? meta: { desktopOnly: true } pour limiter la taille d'écran sur une route
export const routes = [
  ...authRoutes,
  ...dofusRoutes,
  ...riotRoutes,
  ...adminRoutes,
  ...eliteDangerousRoutes,
  ...palworldRoutes,
  ...temtemRoutes,
  ...translationRoutes,
  ...bourseRoutes,
  ...todolistRoutes,
  ...healthRoutes,
  ...overlayRoutes,
  {
    name: 'home',
    path: '/',
    component: Home,
    meta: { requireAuth: true },
  },
  {
    name: 'DofusSwitcher',
    path: '/dofus-switcher',
    component: () => import('@/modules/Dofus/switcher/views/SwitcherView.vue'),
    meta: { requireAuth: false, standalone: true },
  },
  {
    name: 'settings',
    path: '/settings',
    component: () => import('@/modules/Settings/Settings.vue'),
    meta: { requireAuth: true },
  },
  {
    name: 'Downloads',
    path: '/downloads',
    component: () => import('@/modules/Downloads/Downloads.vue'),
    meta: { requireAuth: false },
  },
  {
    name: 'PrivacyPolicy',
    path: '/privacy-policy',
    component: PrivacyPolicy,
    meta: { requireAuth: false },
  },
  {
    name: 'TermsOfService',
    path: '/terms-of-service',
    component: TermsOfService,
    meta: { requireAuth: false },
  },
  {
    name: 'NotFound',
    path: '/:pathMatch(.*)*',
    component: NotFound,
    meta: { requireAuth: false },
  },
];

const router = createRouter({
  history: isElectron ? createWebHashHistory() : createWebHistory(import.meta.env.BASE_URL),
  routes,
});

router.beforeEach(async (to) => {
  //* Fenêtre d'overlay : process à part, sans session ; ses données viennent de la fenêtre principale.
  if (to.meta.overlay === true) return true;

  const ui = useUIStore();
  const auth = useAuthStore();

  const requireAuth = to.meta.requireAuth === true;
  const isLogin = to.path === '/login';

  //* Initialisation auth (UNE SEULE FOIS)
  if (!auth.authInitialized) {
    try {
      ui.setLoading(true);

      //* Même chemin que le refresh en cours de session : refresh puis /me.
      await refreshSession();

      //* Le /me est tolérant à l'échec côté refreshSession pour ne pas casser une
      //* session valide. Au démarrage il n'y a pas de profil à conserver : sans lui,
      //* la session n'est pas exploitable et on repart déconnecté.
      if (!auth.user) {
        auth.logout();
      }
    } catch {
      auth.logout();
    } finally {
      ui.setLoading(false);
      auth.setAuthInitialized();
    }
  }

  //* Route protégée sans utilisateur
  if (requireAuth && !auth.user) {
    return '/login';
  }

  //* Route admin sans rang suffisant
  if (to.meta.requireAdmin && !auth.isAdmin) {
    return '/';
  }

  //* Route d'un module fonctionnel auquel l'utilisateur n'a pas accès.
  //*
  //* Sans ce contrôle, la page s'ouvrait et ses requêtes partaient pour rien : l'écran
  //* affichait ses erreurs 403 une par une, sans jamais dire que le module lui-même était
  //* fermé. Le toast est indispensable — une redirection muette vers l'accueil ressemble à
  //* un bug.
  if (!isModuleAllowed(to)) {
    toast.error("Vous n'avez pas accès à ce module.");
    return '/';
  }

  //* Déjà connecté → pas d’accès à /login
  if (auth.user && isLogin) {
    return '/';
  }

  return true;
});

export default router;
