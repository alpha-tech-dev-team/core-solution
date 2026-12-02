import { createRouter, createWebHistory, type RouteRecordRaw, type Router } from 'vue-router'
import type { Session } from '../auth/session'
import {
  CATCH_ALL_PATTERN,
  ROUTE_META_KEY,
  SHARED_ROUTES,
  SHARED_ROUTE_NAMES,
} from '../constants/routes'
import { SHARED_RESOURCE_KEYS } from '../constants/resource-keys'
import LoginView from '../views/login/LoginView.vue'

export interface AuthRouterOptions {
  session: Session
  routes: RouteRecordRaw[]
  basePath?: string
  translate?: (key: string) => string
  titleSuffix?: string
}

const TITLE_SEPARATOR = ' — '

export function defineAuthRoute(route: RouteRecordRaw): RouteRecordRaw {
  return { ...route, meta: { ...route.meta, [ROUTE_META_KEY.REQUIRES_AUTH]: true } }
}

const loginRoute: RouteRecordRaw = {
  path: SHARED_ROUTES.LOGIN,
  name: SHARED_ROUTE_NAMES.LOGIN,
  component: LoginView,
  meta: { [ROUTE_META_KEY.TITLE]: SHARED_RESOURCE_KEYS.AUTH_LOGIN_TITLE },
}

const catchAllRoute: RouteRecordRaw = {
  path: CATCH_ALL_PATTERN,
  redirect: { name: SHARED_ROUTE_NAMES.LOGIN },
}

function resolveDocumentTitle(
  titleKey: unknown,
  translate: (key: string) => string,
  titleSuffix: string | undefined,
  fallback: string,
): string {
  if (typeof titleKey !== 'string') return fallback

  const pageTitle = translate(titleKey)

  return titleSuffix === undefined ? pageTitle : `${pageTitle}${TITLE_SEPARATOR}${titleSuffix}`
}

export function createAuthRouter(options: AuthRouterOptions): Router {
  const router = createRouter({
    history: createWebHistory(options.basePath ?? import.meta.env.BASE_URL),
    routes: [loginRoute, ...options.routes, catchAllRoute],
  })
  const initialTitle = document.title
  const translate = options.translate

  router.beforeEach(async (to) => {
    if (to.meta[ROUTE_META_KEY.REQUIRES_AUTH]) return await options.session.requireAuth()

    if (to.name === SHARED_ROUTE_NAMES.LOGIN && options.session.useAuthStore().isAuthenticated) {
      return { name: SHARED_ROUTE_NAMES.HOME }
    }

    return undefined
  })

  router.afterEach((to) => {
    if (translate === undefined) return

    document.title = resolveDocumentTitle(
      to.meta[ROUTE_META_KEY.TITLE],
      translate,
      options.titleSuffix,
      initialTitle,
    )
  })

  return router
}
