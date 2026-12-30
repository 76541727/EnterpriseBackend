import { request } from '../request';

export interface PageResult<T> {
  records: T[];
  current: number;
  size: number;
  total: number;
}

export interface SiteSetting {
  settingKey: string;
  settingValue: string;
  settingGroup: string;
  remark: string;
  updatedAt?: string;
}

export interface SinglePage {
  id: number;
  code: string;
  title: string;
  content: string;
  seoTitle: string;
  seoKeywords: string;
  seoDescription: string;
  status: number;
  sortOrder: number;
  createdAt?: string;
  updatedAt?: string;
}

export type CategoryChannel = 'article' | 'product';

export interface Category {
  id: number;
  parentId: number;
  channel: CategoryChannel;
  name: string;
  slug: string;
  summary: string;
  cover: string;
  seoTitle: string;
  seoKeywords: string;
  seoDescription: string;
  sortOrder: number;
  status: number;
  children?: Category[];
  contentCount?: number;
  createdAt?: string;
  updatedAt?: string;
}

export interface Article {
  id: number;
  categoryId: number;
  categoryName?: string;
  title: string;
  subtitle: string;
  summary: string;
  cover: string;
  author: string;
  source: string;
  tags: string;
  content: string;
  seoTitle: string;
  seoKeywords: string;
  seoDescription: string;
  isTop: number;
  isRecommend: number;
  status: number;
  viewCount?: number;
  sortOrder: number;
  publishedAt: string;
  createdAt?: string;
  updatedAt?: string;
}

export interface ProductParam {
  name: string;
  value: string;
}

export interface Product {
  id: number;
  categoryId: number;
  categoryName?: string;
  name: string;
  model: string;
  price: string;
  summary: string;
  cover: string;
  images: string[];
  params: ProductParam[];
  content: string;
  seoTitle: string;
  seoKeywords: string;
  seoDescription: string;
  isRecommend: number;
  status: number;
  viewCount?: number;
  sortOrder: number;
  createdAt?: string;
  updatedAt?: string;
}

export interface Banner {
  id: number;
  groupCode: string;
  title: string;
  subtitle: string;
  image: string;
  linkUrl: string;
  target: '_self' | '_blank';
  sortOrder: number;
  status: number;
  startAt: string | null;
  endAt: string | null;
  createdAt?: string;
  updatedAt?: string;
}

export interface LinkItem {
  id: number;
  name: string;
  url: string;
  logo: string;
  description: string;
  sortOrder: number;
  status: number;
  createdAt?: string;
  updatedAt?: string;
}

export interface MessageItem {
  id: number;
  name: string;
  phone: string;
  email: string;
  company: string;
  subject: string;
  content: string;
  ip: string;
  userAgent: string;
  status: number;
  reply: string;
  repliedAt: string | null;
  createdAt: string;
}

export interface TemplateItem {
  id: number;
  code: string;
  name: string;
  fileName: string;
  description: string;
  content?: string;
  contentLength?: number;
  status: number;
  createdAt?: string;
  updatedAt?: string;
}

export interface UploadRecord {
  id: number;
  fileName: string;
  originalName: string;
  ext: string;
  mime: string;
  sizeBytes: number;
  url: string;
  createdAt?: string;
}

export interface TagGroup {
  name: string;
  items: { tag: string; desc: string }[];
}

export interface DashboardSummary {
  articleCount: number;
  articlePublishedCount: number;
  productCount: number;
  categoryCount: number;
  singlePageCount: number;
  bannerCount: number;
  linkCount: number;
  templateCount: number;
  messageCount: number;
  messageUnreadCount: number;
  totalViewCount: number;
  recentMessages: MessageItem[];
  recentArticles: Article[];
}

type ListParams = Record<string, string | number | null | undefined>;

// ---------------------------------------------------------------- 仪表盘
export function fetchDashboardSummary() {
  return request<DashboardSummary>({ url: '/dashboard/summary' });
}

// ---------------------------------------------------------------- 网站设置
export function fetchSiteSettings() {
  return request<SiteSetting[]>({ url: '/site/settings' });
}

export function saveSiteSettings(items: Pick<SiteSetting, 'settingKey' | 'settingValue' | 'settingGroup'>[]) {
  return request<{ count: number }>({ url: '/site/settings', method: 'put', data: { items } });
}

// ---------------------------------------------------------------- 单页面
export function fetchSinglePages(params: ListParams) {
  return request<PageResult<SinglePage>>({ url: '/single-pages', params });
}

export function fetchAllSinglePages() {
  return request<SinglePage[]>({ url: '/single-pages/all' });
}

export function fetchSinglePage(id: number) {
  return request<SinglePage>({ url: `/single-pages/${id}` });
}

export function createSinglePage(data: Partial<SinglePage>) {
  return request<{ id: number }>({ url: '/single-pages', method: 'post', data });
}

export function updateSinglePage(id: number, data: Partial<SinglePage>) {
  return request<{ id: number }>({ url: `/single-pages/${id}`, method: 'put', data });
}

export function deleteSinglePage(id: number) {
  return request<{ id: number }>({ url: `/single-pages/${id}`, method: 'delete' });
}

// ---------------------------------------------------------------- 栏目
export function fetchCategoryTree(channel?: CategoryChannel) {
  return request<Category[]>({ url: '/categories', params: { tree: 1, channel } });
}

export function fetchAllCategories(channel?: CategoryChannel) {
  return request<Category[]>({ url: '/categories/all', params: { channel } });
}

export function createCategory(data: Partial<Category>) {
  return request<{ id: number }>({ url: '/categories', method: 'post', data });
}

export function updateCategory(id: number, data: Partial<Category>) {
  return request<{ id: number }>({ url: `/categories/${id}`, method: 'put', data });
}

export function deleteCategory(id: number) {
  return request<{ id: number }>({ url: `/categories/${id}`, method: 'delete' });
}

// ---------------------------------------------------------------- 文章
export function fetchArticles(params: ListParams) {
  return request<PageResult<Article>>({ url: '/articles', params });
}

export function fetchArticle(id: number) {
  return request<Article>({ url: `/articles/${id}` });
}

export function createArticle(data: Partial<Article>) {
  return request<{ id: number }>({ url: '/articles', method: 'post', data });
}

export function updateArticle(id: number, data: Partial<Article>) {
  return request<{ id: number }>({ url: `/articles/${id}`, method: 'put', data });
}

export function deleteArticle(id: number) {
  return request<{ id: number }>({ url: `/articles/${id}`, method: 'delete' });
}

export function batchDeleteArticles(ids: number[]) {
  return request<{ count: number }>({ url: '/articles/batch-delete', method: 'post', data: { ids } });
}

// ---------------------------------------------------------------- 产品
export function fetchProducts(params: ListParams) {
  return request<PageResult<Product>>({ url: '/products', params });
}

export function fetchProduct(id: number) {
  return request<Product>({ url: `/products/${id}` });
}

export function createProduct(data: Partial<Product>) {
  return request<{ id: number }>({ url: '/products', method: 'post', data });
}

export function updateProduct(id: number, data: Partial<Product>) {
  return request<{ id: number }>({ url: `/products/${id}`, method: 'put', data });
}

export function deleteProduct(id: number) {
  return request<{ id: number }>({ url: `/products/${id}`, method: 'delete' });
}

export function batchDeleteProducts(ids: number[]) {
  return request<{ count: number }>({ url: '/products/batch-delete', method: 'post', data: { ids } });
}

// ---------------------------------------------------------------- Banner
export function fetchBanners(params: ListParams) {
  return request<PageResult<Banner>>({ url: '/banners', params });
}

export function fetchBannerGroups() {
  return request<string[]>({ url: '/banners/groups' });
}

export function createBanner(data: Partial<Banner>) {
  return request<{ id: number }>({ url: '/banners', method: 'post', data });
}

export function updateBanner(id: number, data: Partial<Banner>) {
  return request<{ id: number }>({ url: `/banners/${id}`, method: 'put', data });
}

export function deleteBanner(id: number) {
  return request<{ id: number }>({ url: `/banners/${id}`, method: 'delete' });
}

// ---------------------------------------------------------------- 友情链接
export function fetchLinks(params: ListParams) {
  return request<PageResult<LinkItem>>({ url: '/links', params });
}

export function createLink(data: Partial<LinkItem>) {
  return request<{ id: number }>({ url: '/links', method: 'post', data });
}

export function updateLink(id: number, data: Partial<LinkItem>) {
  return request<{ id: number }>({ url: `/links/${id}`, method: 'put', data });
}

export function deleteLink(id: number) {
  return request<{ id: number }>({ url: `/links/${id}`, method: 'delete' });
}

// ---------------------------------------------------------------- 留言板
export function fetchMessages(params: ListParams) {
  return request<PageResult<MessageItem>>({ url: '/messages', params });
}

export function fetchMessage(id: number) {
  return request<MessageItem>({ url: `/messages/${id}` });
}

export function replyMessage(id: number, reply: string) {
  return request<{ id: number }>({ url: `/messages/${id}/reply`, method: 'put', data: { reply } });
}

export function setMessageStatus(id: number, status: number) {
  return request<{ id: number }>({ url: `/messages/${id}/status`, method: 'put', data: { status } });
}

export function deleteMessage(id: number) {
  return request<{ id: number }>({ url: `/messages/${id}`, method: 'delete' });
}

// ---------------------------------------------------------------- 模板
export function fetchTemplates() {
  return request<TemplateItem[]>({ url: '/templates' });
}

export function fetchTemplate(id: number) {
  return request<TemplateItem>({ url: `/templates/${id}` });
}

export function createTemplate(data: Partial<TemplateItem>) {
  return request<{ id: number }>({ url: '/templates', method: 'post', data });
}

export function updateTemplate(id: number, data: Partial<TemplateItem>) {
  return request<{ id: number }>({ url: `/templates/${id}`, method: 'put', data });
}

export function deleteTemplate(id: number) {
  return request<{ id: number }>({ url: `/templates/${id}`, method: 'delete' });
}

export function previewTemplate(code: string, content?: string, sampleId?: number | null) {
  return request<{ html: string }>({ url: '/templates/preview', method: 'post', data: { code, content, sampleId } });
}

export function fetchTemplateTags() {
  return request<TagGroup[]>({ url: '/templates/tags' });
}

// ---------------------------------------------------------------- 上传
export function uploadFile(file: File) {
  const data = new FormData();
  data.append('file', file);
  return request<UploadRecord>({ url: '/upload', method: 'post', data });
}

export function fetchUploads(params: ListParams) {
  return request<PageResult<UploadRecord>>({ url: '/media', params });
}

export function deleteUpload(id: number) {
  return request<{ id: number }>({ url: `/media/${id}`, method: 'delete' });
}

export function batchDeleteUploads(ids: number[]) {
  return request<{ count: number }>({ url: '/media/batch-delete', method: 'post', data: { ids } });
}
