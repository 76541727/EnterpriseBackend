<script setup lang="ts">
import { h, onMounted, reactive, ref } from 'vue';
import type { DataTableColumns, FormInst, FormRules } from 'naive-ui';
import { NButton, NPopconfirm, NSpace, NTag } from 'naive-ui';
import { createLink, deleteLink, fetchLinks, updateLink } from '@/service/api/cms';
import type { LinkItem } from '@/service/api/cms';
import { resolveAssetUrl } from '@/utils/cms';

defineOptions({ name: 'OperationLink' });

const loading = ref(false);
const list = ref<LinkItem[]>([]);
const query = reactive({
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

async function loadData() {
  loading.value = true;
  const { data, error } = await fetchLinks({
    page: pagination.page,
    pageSize: pagination.pageSize,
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
  name: '',
  url: '',
  logo: '',
  description: '',
  sortOrder: 0,
  status: 1
});

const rules: FormRules = {
  name: { required: true, message: '请填写链接名称', trigger: ['input', 'blur'] },
  url: [
    { required: true, message: '请填写链接地址', trigger: ['input', 'blur'] },
    { pattern: /^https?:\/\/.+/i, message: '链接地址需以 http:// 或 https:// 开头', trigger: ['input', 'blur'] }
  ]
};

function handleAdd() {
  editingId.value = null;
  model.name = '';
  model.url = '';
  model.logo = '';
  model.description = '';
  model.sortOrder = 0;
  model.status = 1;
  drawerVisible.value = true;
  formRef.value?.restoreValidation();
}

function handleEdit(row: LinkItem) {
  editingId.value = row.id;
  model.name = row.name;
  model.url = row.url;
  model.logo = row.logo;
  model.description = row.description;
  model.sortOrder = row.sortOrder;
  model.status = row.status;
  drawerVisible.value = true;
  formRef.value?.restoreValidation();
}

async function handleSubmit() {
  try {
    await formRef.value?.validate();
  } catch {
    return;
  }
  saving.value = true;
  const payload = { ...model };
  const { error } = editingId.value ? await updateLink(editingId.value, payload) : await createLink(payload);
  saving.value = false;
  if (!error) {
    window.$message?.success(editingId.value ? '修改成功' : '新增成功');
    drawerVisible.value = false;
    loadData();
  }
}

async function handleDelete(row: LinkItem) {
  const { error } = await deleteLink(row.id);
  if (!error) {
    window.$message?.success('删除成功');
    loadData();
  }
}

const columns: DataTableColumns<LinkItem> = [
  { title: 'ID', key: 'id', width: 64 },
  { title: '名称', key: 'name', minWidth: 140, ellipsis: { tooltip: true } },
  {
    title: '链接地址',
    key: 'url',
    minWidth: 220,
    ellipsis: { tooltip: true },
    render: row => h('a', { href: row.url, target: '_blank', rel: 'noopener', class: 'text-#1e6fb8 hover:underline' }, row.url)
  },
  {
    title: 'Logo',
    key: 'logo',
    width: 100,
    render: row =>
      row.logo
        ? h('img', { src: resolveAssetUrl(row.logo), style: 'height: 28px; max-width: 90px; object-fit: contain' })
        : h('span', { class: 'text-#c0c4cc' }, '-')
  },
  { title: '排序', key: 'sortOrder', width: 70 },
  {
    title: '状态',
    key: 'status',
    width: 80,
    render: row => h(NTag, { size: 'small', bordered: false, type: row.status === 1 ? 'success' : 'default' }, () => (row.status === 1 ? '启用' : '停用'))
  },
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
            default: () => '确定删除该友情链接吗？'
          }
        )
      ])
  }
];

onMounted(loadData);
</script>

<template>
  <div class="flex-col-stretch gap-16px">
    <NCard :bordered="false" class="card-wrapper" :content-style="{ padding: '16px 20px' }">
      <div class="flex-y-center justify-between flex-wrap gap-12px">
        <NSpace>
          <NInput v-model:value="query.keyword" placeholder="搜索名称 / 地址" clearable class="w-220px" @keyup.enter="handleSearch" />
          <NSelect
            v-model:value="query.status"
            class="w-120px"
            placeholder="状态"
            clearable
            :options="[
              { label: '启用', value: 1 },
              { label: '停用', value: 0 }
            ]"
          />
          <NButton type="primary" @click="handleSearch">查询</NButton>
          <NButton @click="handleReset">重置</NButton>
        </NSpace>
        <NButton type="primary" @click="handleAdd">
          <template #icon><span class="i-mdi:plus"></span></template>
          新增友情链接
        </NButton>
      </div>
    </NCard>

    <NCard :bordered="false" class="card-wrapper">
      <NDataTable
        remote
        :loading="loading"
        :columns="columns"
        :data="list"
        :pagination="pagination"
        :row-key="(row: LinkItem) => row.id"
        :scroll-x="950"
      />
    </NCard>

    <NDrawer v-model:show="drawerVisible" :width="560" placement="right">
      <NDrawerContent :title="editingId ? '编辑友情链接' : '新增友情链接'" closable>
        <NForm ref="formRef" :model="model" :rules="rules" label-placement="top">
          <NFormItem path="name" label="链接名称">
            <NInput v-model:value="model.name" placeholder="例如：工业气体协会" maxlength="100" />
          </NFormItem>
          <NFormItem path="url" label="链接地址">
            <NInput v-model:value="model.url" placeholder="https://" maxlength="500" />
          </NFormItem>
          <NFormItem label="Logo（选填）">
            <ImageUploader v-model:model-value="model.logo" width="180px" height="64px" />
          </NFormItem>
          <NFormItem label="描述（选填）">
            <NInput v-model:value="model.description" type="textarea" :rows="2" maxlength="300" />
          </NFormItem>
          <NGrid :cols="2" :x-gap="16">
            <NFormItem label="排序（越小越靠前）">
              <NInputNumber v-model:value="model.sortOrder" :min="0" class="w-full" />
            </NFormItem>
            <NFormItem label="状态">
              <NRadioGroup v-model:value="model.status">
                <NRadioButton :value="1">启用</NRadioButton>
                <NRadioButton :value="0">停用</NRadioButton>
              </NRadioGroup>
            </NFormItem>
          </NGrid>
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
