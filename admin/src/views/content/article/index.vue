<script setup lang="ts">
import { h, computed, onMounted, reactive, ref } from 'vue';
import type { DataTableColumns, FormInst, FormRules } from 'naive-ui';
import { NButton, NPopconfirm, NSpace, NTag } from 'naive-ui';
import {
  batchDeleteArticles,
  createArticle,
  deleteArticle,
  fetchArticles,
  fetchArticle,
  fetchCategoryTree,
  updateArticle
} from '@/service/api/cms';
import type { Article, Category } from '@/service/api/cms';
import { nowString, toCategoryOptions } from '@/utils/cms';

defineOptions({ name: 'ContentArticle' });

const loading = ref(false);
const list = ref<Article[]>([]);
const categories = ref<Category[]>([]);
const checkedRowKeys = ref<number[]>([]);
const query = reactive({
  categoryId: null as number | null,
  keyword: '',
  status: null as number | null
});
const pagination = reactive({
  page: 1,
  pageSize: 10,
  itemCount: 0,
  showSizePicker: true,
  pageSizes: [10, 20, 50],
  prefix: (info: { itemCount: number }) => `共 ${info.itemCount} 条`,
  onChange: (page: number) => {
    pagination.page = page;
  },
  onUpdatePageSize: (size: number) => {
    pagination.pageSize = size;
    pagination.page = 1;
  }
});

const categoryOptions = computed(() => toCategoryOptions(categories.value));

async function loadCategories() {
  const { data, error } = await fetchCategoryTree('article');
  if (!error && data) categories.value = data;
}

async function loadData() {
  loading.value = true;
  const { data, error } = await fetchArticles({
    page: pagination.page,
    pageSize: pagination.pageSize,
    categoryId: query.categoryId ?? undefined,
    keyword: query.keyword || undefined,
    status: query.status ?? undefined
  });
  loading.value = false;
  if (!error && data) {
    list.value = data.records;
    pagination.itemCount = data.total;
  }
}

function handleSearch() {
  pagination.page = 1;
  loadData();
}

function handleReset() {
  query.categoryId = null;
  query.keyword = '';
  query.status = null;
  handleSearch();
}

// ---------------- 抽屉表单 ----------------
const drawerVisible = ref(false);
const saving = ref(false);
const editingId = ref<number | null>(null);
const formRef = ref<FormInst | null>(null);

const model = reactive({
  categoryId: null as number | null,
  title: '',
  subtitle: '',
  summary: '',
  cover: '',
  author: '',
  source: '',
  tags: '',
  content: '',
  seoTitle: '',
  seoKeywords: '',
  seoDescription: '',
  isTop: 0,
  isRecommend: 0,
  status: 1,
  sortOrder: 0,
  publishedAt: ''
});

const rules: FormRules = {
  categoryId: { type: 'number', required: true, message: '请选择所属栏目', trigger: ['change', 'blur'] },
  title: { required: true, message: '请填写文章标题', trigger: ['input', 'blur'] }
};

function handleAdd() {
  editingId.value = null;
  model.categoryId = query.categoryId || null;
  model.title = '';
  model.subtitle = '';
  model.summary = '';
  model.cover = '';
  model.author = '';
  model.source = '';
  model.tags = '';
  model.content = '';
  model.seoTitle = '';
  model.seoKeywords = '';
  model.seoDescription = '';
  model.isTop = 0;
  model.isRecommend = 0;
  model.status = 1;
  model.sortOrder = 0;
  model.publishedAt = nowString();
  drawerVisible.value = true;
  formRef.value?.restoreValidation();
}

async function handleEdit(row: Article) {
  editingId.value = row.id;
  const { data, error } = await fetchArticle(row.id);
  const detail = !error && data ? data : row;
  model.categoryId = detail.categoryId;
  model.title = detail.title;
  model.subtitle = detail.subtitle;
  model.summary = detail.summary;
  model.cover = detail.cover;
  model.author = detail.author;
  model.source = detail.source;
  model.tags = detail.tags;
  model.content = detail.content;
  model.seoTitle = detail.seoTitle;
  model.seoKeywords = detail.seoKeywords;
  model.seoDescription = detail.seoDescription;
  model.isTop = detail.isTop;
  model.isRecommend = detail.isRecommend;
  model.status = detail.status;
  model.sortOrder = detail.sortOrder;
  model.publishedAt = detail.publishedAt;
  drawerVisible.value = true;
  formRef.value?.restoreValidation();
}

async function handleSubmit() {
  try {
    await formRef.value?.validate();
  } catch {
    return;
  }
  if (!model.categoryId) return;
  saving.value = true;
  const payload: Partial<Article> = {
    ...model,
    categoryId: model.categoryId,
    publishedAt: model.publishedAt || nowString()
  };
  const { error } = editingId.value ? await updateArticle(editingId.value, payload) : await createArticle(payload);
  saving.value = false;
  if (!error) {
    window.$message?.success(editingId.value ? '修改成功' : '新增成功');
    drawerVisible.value = false;
    loadData();
  }
}

async function handleDelete(row: Article) {
  const { error } = await deleteArticle(row.id);
  if (!error) {
    window.$message?.success('删除成功');
    loadData();
  }
}

async function handleBatchDelete() {
  if (!checkedRowKeys.value.length) return;
  const { error } = await batchDeleteArticles(checkedRowKeys.value);
  if (!error) {
    window.$message?.success(`已删除 ${checkedRowKeys.value.length} 篇文章`);
    checkedRowKeys.value = [];
    loadData();
  }
}

const columns: DataTableColumns<Article> = [
  { type: 'selection', width: 44 },
  { title: 'ID', key: 'id', width: 64 },
  {
    title: '标题',
    key: 'title',
    minWidth: 260,
    render: row =>
      h('div', { class: 'flex-y-center gap-6px min-w-0' }, [
        row.isTop === 1 ? h(NTag, { size: 'tiny', type: 'error', bordered: false }, () => '置顶') : null,
        row.isRecommend === 1 ? h(NTag, { size: 'tiny', type: 'warning', bordered: false }, () => '推荐') : null,
        h('span', { class: 'truncate' }, row.title)
      ])
  },
  { title: '栏目', key: 'categoryName', width: 110, ellipsis: { tooltip: true } },
  {
    title: '状态',
    key: 'status',
    width: 80,
    render: row => h(NTag, { size: 'small', bordered: false, type: row.status === 1 ? 'success' : 'default' }, () => (row.status === 1 ? '已发布' : '草稿'))
  },
  { title: '阅读', key: 'viewCount', width: 70 },
  { title: '发布时间', key: 'publishedAt', width: 165 },
  {
    title: '操作',
    key: 'action',
    width: 130,
    fixed: 'right',
    render: row =>
      h(NSpace, { size: 2 }, () => [
        h(NButton, { size: 'tiny', quaternary: true, type: 'primary', onClick: () => handleEdit(row) }, () => '编辑'),
        h(
          NPopconfirm,
          { onPositiveClick: () => handleDelete(row) },
          {
            trigger: () => h(NButton, { size: 'tiny', quaternary: true, type: 'error' }, () => '删除'),
            default: () => '确定删除该文章吗？'
          }
        )
      ])
  }
];

onMounted(() => {
  loadCategories();
  loadData();
});
</script>

<template>
  <div class="flex-col-stretch gap-16px">
    <NCard :bordered="false" class="card-wrapper" :content-style="{ padding: '16px 20px' }">
      <div class="flex-y-center justify-between flex-wrap gap-12px">
        <NSpace>
          <NTreeSelect
            v-model:value="query.categoryId"
            :options="categoryOptions"
            placeholder="全部栏目"
            clearable
            default-expand-all
            class="w-200px"
          />
          <NInput v-model:value="query.keyword" placeholder="搜索标题 / 摘要 / 标签" clearable class="w-220px" @keyup.enter="handleSearch" />
          <NSelect
            v-model:value="query.status"
            class="w-130px"
            placeholder="状态"
            clearable
            :options="[
              { label: '已发布', value: 1 },
              { label: '草稿', value: 0 }
            ]"
          />
          <NButton type="primary" @click="handleSearch">查询</NButton>
          <NButton @click="handleReset">重置</NButton>
          <NPopconfirm @positive-click="handleBatchDelete">
            <template #trigger>
              <NButton type="error" secondary :disabled="!checkedRowKeys.length">
                批量删除{{ checkedRowKeys.length ? `（${checkedRowKeys.length}）` : '' }}
              </NButton>
            </template>
            确定删除选中的 {{ checkedRowKeys.length }} 篇文章吗？
          </NPopconfirm>
        </NSpace>
        <NButton type="primary" @click="handleAdd">
          <template #icon><span class="i-mdi:plus"></span></template>
          写文章
        </NButton>
      </div>
    </NCard>

    <NCard :bordered="false" class="card-wrapper">
      <NDataTable
        v-model:checked-row-keys="checkedRowKeys"
        remote
        :loading="loading"
        :columns="columns"
        :data="list"
        :pagination="pagination"
        :row-key="(row: Article) => row.id"
        :scroll-x="1000"
      />
    </NCard>

    <NDrawer v-model:show="drawerVisible" :width="760" placement="right">
      <NDrawerContent :title="editingId ? '编辑文章' : '写文章'" closable>
        <NForm ref="formRef" :model="model" :rules="rules" label-placement="top">
          <NGrid :cols="2" :x-gap="16">
            <NFormItem path="categoryId" label="所属栏目">
              <NTreeSelect
                v-model:value="model.categoryId"
                :options="categoryOptions"
                placeholder="请选择栏目"
                default-expand-all
                class="w-full"
              />
            </NFormItem>
            <NFormItem label="发布时间">
              <NDatePicker
                v-model:formatted-value="model.publishedAt"
                type="datetime"
                value-format="yyyy-MM-dd HH:mm:ss"
                class="w-full"
              />
            </NFormItem>
          </NGrid>
          <NFormItem path="title" label="文章标题">
            <NInput v-model:value="model.title" placeholder="请输入标题" maxlength="200" show-count />
          </NFormItem>
          <NFormItem label="副标题（选填）">
            <NInput v-model:value="model.subtitle" placeholder="副标题" maxlength="200" />
          </NFormItem>
          <NFormItem label="摘要（列表页与 SEO 描述常用）">
            <NInput v-model:value="model.summary" type="textarea" :rows="2" maxlength="1000" show-count />
          </NFormItem>
          <NGrid :cols="2" :x-gap="16">
            <NFormItem label="作者">
              <NInput v-model:value="model.author" placeholder="admin" maxlength="64" />
            </NFormItem>
            <NFormItem label="来源">
              <NInput v-model:value="model.source" placeholder="本站" maxlength="100" />
            </NFormItem>
          </NGrid>
          <NFormItem label="标签（英文逗号分隔，用于搜索）">
            <NInput v-model:value="model.tags" placeholder="如：液位监测,物联网" maxlength="300" />
          </NFormItem>
          <NFormItem label="封面图">
            <ImageUploader v-model:model-value="model.cover" width="220px" height="130px" />
          </NFormItem>
          <NFormItem label="正文内容（支持 HTML）">
            <NInput
              v-model:value="model.content"
              type="textarea"
              :rows="12"
              placeholder="<p>正文内容...</p>"
              :input-props="{ style: 'font-family: Consolas, Monaco, monospace; font-size: 13px' }"
            />
          </NFormItem>
          <NGrid :cols="3" :x-gap="16">
            <NFormItem label="置顶">
              <NSwitch v-model:value="model.isTop" :checked-value="1" :unchecked-value="0" />
            </NFormItem>
            <NFormItem label="推荐">
              <NSwitch v-model:value="model.isRecommend" :checked-value="1" :unchecked-value="0" />
            </NFormItem>
            <NFormItem label="状态">
              <NRadioGroup v-model:value="model.status">
                <NRadioButton :value="1">发布</NRadioButton>
                <NRadioButton :value="0">草稿</NRadioButton>
              </NRadioGroup>
            </NFormItem>
          </NGrid>
          <NFormItem label="排序（越小越靠前）">
            <NInputNumber v-model:value="model.sortOrder" :min="0" class="w-150px" />
          </NFormItem>
          <NCollapse>
            <NCollapseItem title="SEO 设置（选填）" name="seo">
              <NFormItem label="SEO 标题">
                <NInput v-model:value="model.seoTitle" placeholder="留空则使用“文章标题 - 网站名称”" />
              </NFormItem>
              <NFormItem label="SEO 关键词">
                <NInput v-model:value="model.seoKeywords" placeholder="多个关键词用英文逗号分隔" />
              </NFormItem>
              <NFormItem label="SEO 描述">
                <NInput v-model:value="model.seoDescription" type="textarea" :rows="2" />
              </NFormItem>
            </NCollapseItem>
          </NCollapse>
        </NForm>
        <template #footer>
          <NSpace justify="end">
            <NButton @click="drawerVisible = false">取消</NButton>
            <NButton type="primary" :loading="saving" @click="handleSubmit">保存</NButton>
          </NSpace>
        </template>
      </NDrawerContent>
    </NDrawer>
  </div>
</template>

<style scoped></style>
