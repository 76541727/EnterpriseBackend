import type { RouteMeta } from 'vue-router';
import type { RouteKey } from '@elegant-router/types';
import ElegantVueRouter from '@elegant-router/vue/vite';

export function setupElegantRouter() {
  return ElegantVueRouter({
    layouts: {
      base: 'src/layouts/base-layout/index.vue',
      blank: 'src/layouts/blank-layout/index.vue'
    },
    routePathTransformer(routeName, routePath) {
      const key = routeName as RouteKey;

      if (key === 'login') {
        const modules: UnionKey.LoginModule[] = ['pwd-login', 'code-login', 'register', 'reset-pwd', 'bind-wechat'];

        const moduleReg = modules.join('|');

        return `/login/:module(${moduleReg})?`;
      }

      return routePath;
    },
    onRouteMetaGen(routeName) {
      const key = routeName as RouteKey;

      const constantRoutes: RouteKey[] = ['login', '403', '404', '500'];

      const meta: Partial<RouteMeta> = {
        title: key,
        i18nKey: `route.${key}` as App.I18n.I18nKey
      };

      if (constantRoutes.includes(key)) {
        meta.constant = true;
      }

      // 菜单图标与排序（CMS 后台的路由）
      const routeMetaMap: Record<string, Partial<RouteMeta>> = {
        home: { icon: 'mdi:monitor-dashboard', order: 1 },
        site: { icon: 'mdi:cog-outline', order: 2 },
        site_setting: { icon: 'mdi:tune-variant', order: 1 },
        content: { icon: 'mdi:file-document-multiple-outline', order: 3 },
        content_page: { icon: 'mdi:file-document-outline', order: 1 },
        content_category: { icon: 'mdi:sitemap-outline', order: 2 },
        content_article: { icon: 'mdi:newspaper-variant-outline', order: 3 },
        content_product: { icon: 'mdi:package-variant-closed', order: 4 },
        operation: { icon: 'mdi:bullhorn-outline', order: 4 },
        operation_banner: { icon: 'mdi:image-multiple-outline', order: 1 },
        operation_link: { icon: 'mdi:link-variant', order: 2 },
        operation_message: { icon: 'mdi:message-text-outline', order: 3 },
        media: { icon: 'mdi:image-album', order: 5 },
        template: { icon: 'mdi:code-braces-box', order: 6 },
        password: { icon: 'mdi:lock-reset', order: 7 }
      };

      Object.assign(meta, routeMetaMap[key] || {});

      return meta;
    }
  });
}
