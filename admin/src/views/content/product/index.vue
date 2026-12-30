<script setup lang="ts">
import { h, computed, onMounted, reactive, ref } from 'vue';
import type { DataTableColumns, FormInst, FormRules } from 'naive-ui';
import { NButton, NPopconfirm, NSpace, NTag } from 'naive-ui';
import {
  batchDeleteProducts,
  createProduct,
  deleteProduct,
  fetchCategoryTree,
  fetchProduct,
  fetchProducts,
  updateProduct
} from '@/service/api/cms';
import type { Category, Product } from '@/service/api/cms';
import { toCategoryOptions } from '@/utils/cms';

defineOptions({ name: 'ContentProduct' });

const loading = ref(false);
const list = ref<Product[]>([]);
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
  const { data, error } = await fetchCategoryTree('product');
  if (!error && data) categories.value = data;
}

async function loadData() {
  loading.value = true;
  const { data, error } = await fetchProducts({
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
const newImage = ref('');

const model = reactive({
  categoryId: null as number | null,
  name: '',
  model: '',
  price: '',
  summary: '',
  cover: '',
  images: [] as string[],
  params: [] as { name: string; value: string }[],
  content: '',
  seoTitle: '',
  seoKeywords: '',
  seoDescription: '',
  isRecommend: 0,
  status: 1,
  sortOrder: 0
});

const rules: FormRules = {
  categoryId: { type: 'number', required: true, message: '请选择所属栏目', trigger: ['change', 'blur'] },
  name: { required: true, message: '请填写产品名称', trigger: ['input', 'blur'] }
};

function handleAdd() {
  editingId.value = null;
  model.categoryId = query.categoryId || null;
  model.name = '';
  model.model = '';
  model.price = '';
  model.summary = '';
  model.cover = '';
  model.images = [];
  model.params = [];
  model.content = '';
  model.seoTitle = '';
  model.seoKeywords = '';
  model.seoDescription = '';
  model.isRecommend = 0;
  model.status = 1;
  model.sortOrder = 0;
  newImage.value = '';
  drawerVisible.value = true;
  formRef.value?.restoreValidation();
}

async function handleEdit(row: Product) {
  editingId.value = row.id;
  const { data, error } = await fetchProduct(row.id);
  const detail = !error && data ? data : row;
  model.categoryId = detail.categoryId;
  model.name = detail.name;
  model.model = detail.model;
  model.price = detail.price;
  model.summary = detail.summary;
  model.cover = detail.cover;
  model.images = [...(detail.images || [])];
  model.params = (detail.params || []).map(p => ({ name: p.name, value: p.value }));
  model.content = detail.content;
  model.seoTitle = detail.seoTitle;
  model.seoKeywords = detail.seoKeywords;
  model.seoDescription = detail.seoDescription;
  model.isRecommend = detail.isRecommend;
  model.status = detail.status;
  model.sortOrder = detail.sortOrder;
  newImage.value = '';
  drawerVisible.value = true;
  formRef.value?.restoreValidation();
}

function handleNewImage(url: string) {
  if (url) {
    model.images.push(url);
    newImage.value = '';
  }
}

function removeImage(index: number) {
  model.images.splice(index, 1);
}

function addParam() {
  model.params.push({ name: '', value: '' });
}

function removeParam(index: number) {
  model.params.splice(index, 1);
}

async function handleSubmit() {
  try {
    await formRef.value?.validate();
  } catch {
    return;
  }
  if (!model.categoryId) return;
  saving.value = true;
  const payload: Partial<Product> = {
    ...model,
    categoryId: model.categoryId,
    images: model.images.filter(Boolean),
    params: model.params.filter(p => p.name.trim() || p.value.trim())
  };
  const { error } = editingId.value ? await updateProduct(editingId.value, payload) : await createProduct(payload);
  saving.value = false;
  if (!error) {
    window.$message?.success(editingId.value ? '修改成功' : '新增成功');
    drawerVisible.value = false;
    loadData();
  }
}

async function handleDelete(row: Product) {
  const { error } = await deleteProduct(row.id);
  if (!error) {
    window.$message?.success('删除成功');
    loadData();
  }
}

async function handleBatchDelete() {
  if (!checkedRowKeys.value.length) return;
  const { error } = await batchDeleteProducts(checkedRowKeys.value);
  if (!error) {
    window.$message?.success(`已删除 ${checkedRowKeys.value.length} 个产品`);
    checkedRowKeys.value = [];
    loadData();
  }
}

const columns: DataTableColumns<Product> = [
  { type: 'selection', width: 44 },
  { title: 'ID', key: 'id', width: 64 },
  {
    title: '产品名称',
    key: 'name',
    minWidth: 220,
    render: row =>
      h('div', { class: 'flex-y-center gap-6px min-w-0' }, [
        row.isRecommend === 1 ? h(NTag, { size: 'tiny', type: 'warning', bordered: false }, () => '推荐') : null,
        h('span', { class: 'truncate' }, row.name)
      ])
  },
  { title: '型号', key: 'model', width: 120, ellipsis: { tooltip: true } },
  { title: '栏目', key: 'categoryName', width: 120, ellipsis: { tooltip: true } },
  { title: '价格', key: 'price', width: 90 },
  {
    title: '状态',
    key: 'status',
    width: 80,
    render: row => h(NTag, { size: 'small', bordered: false, type: row.status === 1 ? 'success' : 'default' }, () => (row.status === 1 ? '上架' : '下架'))
  },
  { title: '浏览', key: 'viewCount', width: 70 },
  { title: '排序', key: 'sortOrder', width: 70 },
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
            default: () => '确定删除该产品吗？'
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
          <NInput v-model:value="query.keyword" placeholder="搜索名称 / 型号 / 简介" clearable class="w-220px" @keyup.enter="handleSearch" />
          <NSelect
            v-model:value="query.status"
            class="w-120px"
            placeholder="状态"
            clearable
            :options="[
              { label: '上架', value: 1 },
              { label: '下架', value: 0 }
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
            确定删除选中的 {{ checkedRowKeys.length }} 个产品吗？
          </NPopconfirm>
        </NSpace>
        <NButton type="primary" @click="handleAdd">
          <template #icon><span class="i-mdi:plus"></span></template>
          新增产品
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
        :row-key="(row: Product) => row.id"
        :scroll-x="1050"
      />
    </NCard>

    <NDrawer v-model:show="drawerVisible" :width="760" placement="right">
      <NDrawerContent :title="editingId ? '编辑产品' : '新增产品'" closable>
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
            <NFormItem label="排序（越小越靠前）">
              <NInputNumber v-model:value="model.sortOrder" :min="0" class="w-full" />
            </NFormItem>
          </NGrid>
          <NFormItem path="name" label="产品名称">
            <NInput v-model:value="model.name" placeholder="请输入产品名称" maxlength="200" show-count />
          </NFormItem>
          <NGrid :cols="2" :x-gap="16">
            <NFormItem label="型号 / 规格">
              <NInput v-model:value="model.model" placeholder="如：LH-LL-200" maxlength="100" />
            </NFormItem>
            <NFormItem label="价格（可填“面议”）">
              <NInput v-model:value="model.price" placeholder="面议" maxlength="100" />
            </NFormItem>
          </NGrid>
          <NFormItem label="产品简介">
            <NInput v-model:value="model.summary" type="textarea" :rows="2" maxlength="1000" show-count />
          </NFormItem>
          <NFormItem label="封面图">
            <ImageUploader v-model:model-value="model.cover" width="220px" height="140px" />
          </NFormItem>
          <NFormItem label="产品图集">
            <div class="flex flex-wrap gap-12px">
              <div v-for="(img, index) in model.images" :key="index" class="relative">
                <ImageUploader :model-value="img" width="140px" height="100px" @update:model-value="val => (model.images[index] = val)" />
                <NButton class="!absolute -right-8px -top-8px" size="tiny" circle type="error" @click="removeImage(index)">
                  <template #icon><span class="i-mdi:close"></span></template>
                </NButton>
              </div>
              <ImageUploader :model-value="newImage" width="140px" height="100px" @update:model-value="handleNewImage" />
            </div>
          </NFormItem>
          <NFormItem label="技术参数">
            <div class="w-full flex-col gap-8px">
              <div v-for="(param, index) in model.params" :key="index" class="flex-y-center gap-8px">
                <NInput v-model:value="param.name" placeholder="参数名，如：量程" class="w-180px" />
                <NInput v-model:value="param.value" placeholder="参数值，如：0-3 m" class="flex-1" />
                <NButton size="small" quaternary type="error" @click="removeParam(index)">删除</NButton>
              </div>
              <div>
                <NButton size="small" dashed @click="addParam">
                  <template #icon><span class="i-mdi:plus"></span></template>
                  添加参数
                </NButton>
              </div>
            </div>
          </NFormItem>
          <NFormItem label="产品详情（支持 HTML）">
            <NInput
              v-model:value="model.content"
              type="textarea"
              :rows="10"
              placeholder="<p>产品详细介绍...</p>"
              :input-props="{ style: 'font-family: Consolas, Monaco, monospace; font-size: 13px' }"
            />
          </NFormItem>
          <NGrid :cols="2" :x-gap="16">
            <NFormItem label="推荐产品">
              <NSwitch v-model:value="model.isRecommend" :checked-value="1" :unchecked-value="0" />
            </NFormItem>
            <NFormItem label="状态">
              <NRadioGroup v-model:value="model.status">
                <NRadioButton :value="1">上架</NRadioButton>
                <NRadioButton :value="0">下架</NRadioButton>
              </NRadioGroup>
            </NFormItem>
          </NGrid>
          <NCollapse>
            <NCollapseItem title="SEO 设置（选填）" name="seo">
              <NFormItem label="SEO 标题">
                <NInput v-model:value="model.seoTitle" placeholder="留空则使用“产品名称 - 网站名称”" />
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
