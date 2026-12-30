import type { Category } from '@/service/api/cms';

export interface CategoryOption {
  label: string;
  value: number;
  key: number;
  children?: CategoryOption[];
}

/** 栏目树 → NTreeSelect 选项 */
export function toCategoryOptions(tree: Category[]): CategoryOption[] {
  return (tree || []).map(item => {
    const children = item.children?.length ? toCategoryOptions(item.children) : undefined;
    return {
      label: item.name + (item.status === 0 ? '（已停用）' : ''),
      value: item.id,
      key: item.id,
      children
    };
  });
}

/** 扁平化栏目树为 id → 栏目 的映射 */
export function flattenCategoryMap(list: Category[], map = new Map<number, Category>()): Map<number, Category> {
  (list || []).forEach(item => {
    map.set(item.id, item);
    if (item.children?.length) flattenCategoryMap(item.children, map);
  });
  return map;
}

/** 过滤掉指定栏目及其子孙栏目（编辑栏目选择上级时避免形成环） */
export function excludeCategorySubtree(tree: Category[], excludeId: number | null): Category[] {
  if (!excludeId) return tree;
  const filterList = (list: Category[], excluded: boolean): Category[] =>
    (list || [])
      .filter(item => !(excluded || item.id === excludeId))
      .map(item => ({
        ...item,
        children: item.children ? filterList(item.children, excluded || item.id === excludeId) : undefined
      }));
  return filterList(tree, false);
}

/** 当前时间字符串 yyyy-MM-dd HH:mm:ss（与后端 JSON 时间格式一致） */
export function nowString(): string {
  const d = new Date();
  const p = (n: number) => String(n).padStart(2, '0');
  return `${d.getFullYear()}-${p(d.getMonth() + 1)}-${p(d.getDate())} ${p(d.getHours())}:${p(d.getMinutes())}:${p(d.getSeconds())}`;
}

/**
 * 资源地址：开发环境走 vite 代理（/uploads），生产环境拼后端地址
 * 数据库里统一存相对地址（/uploads/xxxx.png），方便前台模板直接引用
 */
export function resolveAssetUrl(url?: string | null): string {
  if (!url) return '';
  if (/^(https?:)?\/\//i.test(url) || url.startsWith('data:') || url.startsWith('blob:')) return url;
  if (import.meta.env.DEV) return url;
  return `${import.meta.env.VITE_SERVICE_BASE_URL}${url}`;
}

export function formatSize(bytes?: number): string {
  if (!bytes) return '0 B';
  if (bytes < 1024) return `${bytes} B`;
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`;
  return `${(bytes / 1024 / 1024).toFixed(2)} MB`;
}

/**
 * 模板预览 HTML 处理：生产环境后台与后端不同源，把模板里 /uploads/ 的资源地址补全为后端地址
 */
export function resolvePreviewHtml(html: string): string {
  if (import.meta.env.DEV || !html) return html;
  const base = import.meta.env.VITE_SERVICE_BASE_URL.replace(/\/$/, '');
  return html.replace(/(src|href)="\/uploads\//g, `$1="${base}/uploads/`);
}
