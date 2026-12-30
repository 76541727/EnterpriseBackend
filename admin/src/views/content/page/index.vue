<script setup lang="ts">
import { h, onMounted, reactive, ref } from 'vue';
import type { DataTableColumns, FormInst, FormRules } from 'naive-ui';
import { NButton, NPopconfirm, NSpace, NSwitch, NTag } from 'naive-ui';
import { createSinglePage, deleteSinglePage, fetchSinglePages, updateSinglePage } from '@/service/api/cms';
import type { SinglePage } from '@/service/api/cms';

defineOptions({ name: 'ContentPage' });

const loading = ref(false);
const list = ref<SinglePage[]>([]);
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
  const { data, error } = await fetchSinglePages({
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
  code: '',
  title: '',
  content: '',
  seoTitle: '',
  seoKeywords: '',
  seoDescription: '',
  status: 1,
  sortOrder: 0
});

const rules: FormRules = {
  title: { required: true, message: '请填写页面标题', trigger: ['input', 'blur'] },
  code: [
    { required: true, message: '请填写页面标识', trigger: ['input', 'blur'] },
    { pattern: /^[a-zA-Z][a-zA-Z0-9_-]{0,63}$/, message: '以字母开头，仅限字母、数字、下划线、中划线', trigger: ['input', 'blur'] }
  ]
};

function resetModel() {
  model.code = '';
  model.title = '';
  model.content = '';
  model.seoTitle = '';
  model.seoKeywords = '';
  model.seoDescription = '';
  model.status = 1;
  model.sortOrder = 0;
}

function handleAdd() {
  editingId.value = null;
  resetModel();
  drawerVisible.value = true;
  formRef.value?.restoreValidation();
}

function handleEdit(row: SinglePage) {
  editingId.value = row.id;
  model.code = row.code;
  model.title = row.title;
  model.content = row.content;
  model.seoTitle = row.seoTitle;
  model.seoKeywords = row.seoKeywords;
  model.seoDescription = row.seoDescription;
  model.status = row.status;
  model.sortOrder = row.sortOrder;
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
  const { error } = editingId.value ? await updateSinglePage(editingId.value, payload) : await createSinglePage(payload);
  saving.value = false;
  if (!error) {
    window.$message?.success(editingId.value ? '修改成功' : '新增成功');
    drawerVisible.value = false;
    loadData();
  }
}

async function handleToggleStatus(row: SinglePage) {
  const next = row.status === 1 ? 0 : 1;
  const { error } = await updateSinglePage(row.id, { ...row, status: next });
  if (!error) {
    row.status = next;
    window.$message?.success(next === 1 ? '已启用' : '已停用');
  }
}

async function handleDelete(row: SinglePage) {
  const { error } = await deleteSinglePage(row.id);
  if (!error) {
    window.$message?.success('删除成功');
    loadData();
  }
}

const columns: DataTableColumns<SinglePage> = [
  { title: 'ID', key: 'id', width: 70 },
  { title: '页面标题', key: 'title', minWidth: 180, ellipsis: { tooltip: true } },
  {
    title: '页面标识',
    key: 'code',
    width: 160,
    render: row => h(NTag, { size: 'small', bordered: false, type: 'info' }, () => row.code)
  },
  {
    title: '前台地址',
    key: 'url',
    width: 150,
    render: row => h('span', { class: 'text-12px text-#6b7280' }, `/page/${row.code}`)
  },
  { title: '排序', key: 'sortOrder', width: 80 },
  {
    title: '状态',
    key: 'status',
    width: 90,
    render: row =>
      h(NSwitch, {
        value: row.status === 1,
        size: 'small',
        onUpdateValue: () => handleToggleStatus(row)
      })
  },
  { title: '更新时间', key: 'updatedAt', width: 170 },
  {
    title: '操作',
    key: 'action',
    width: 140,
    fixed: 'right',
    render: row =>
      h(NSpace, { size: 4 }, () => [
        h(NButton, { size: 'tiny', quaternary: true, type: 'primary', onClick: () => handleEdit(row) }, () => '编辑'),
        h(
          NPopconfirm,
          { onPositiveClick: () => handleDelete(row) },
          {
            trigger: () => h(NButton, { size: 'tiny', quaternary: true, type: 'error' }, () => '删除'),
            default: () => '确定删除该单页面吗？'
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
          <NInput v-model:value="query.keyword" placeholder="搜索标题 / 页面标识" clearable class="w-220px" @keyup.enter="handleSearch" />
          <NSelect
            v-model:value="query.status"
            class="w-130px"
            placeholder="状态"
            clearable
            :options="[
              { label: '已启用', value: 1 },
              { label: '已停用', value: 0 }
            ]"
          />
          <NButton type="primary" @click="handleSearch">查询</NButton>
          <NButton @click="handleReset">重置</NButton>
        </NSpace>
        <NButton type="primary" @click="handleAdd">
          <template #icon><span class="i-mdi:plus"></span></template>
          新增单页面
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
        :row-key="(row: SinglePage) => row.id"
        :scroll-x="900"
      />
    </NCard>

    <NDrawer v-model:show="drawerVisible" :width="620" placement="right">
      <NDrawerContent :title="editingId ? '编辑单页面' : '新增单页面'" closable>
        <NForm ref="formRef" :model="model" :rules="rules" label-placement="top">
          <NFormItem path="title" label="页面标题">
            <NInput v-model:value="model.title" placeholder="例如：关于我们" maxlength="200" show-count />
          </NFormItem>
          <NFormItem path="code" label="页面标识 code">
            <NInput v-model:value="model.code" placeholder="例如：about，前台访问 /page/about" :disabled="!!editingId" />
          </NFormItem>
          <NFormItem path="content" label="页面内容（支持 HTML）">
            <NInput
              v-model:value="model.content"
              type="textarea"
              :rows="10"
              placeholder="<p>公司介绍内容...</p>"
              :input-props="{ style: 'font-family: Consolas, Monaco, monospace; font-size: 13px' }"
            />
          </NFormItem>
          <NDivider title-placement="left" class="text-13px">SEO 设置（可选）</NDivider>
          <NFormItem label="SEO 标题">
            <NInput v-model:value="model.seoTitle" placeholder="留空则使用“页面标题 - 网站名称”" />
          </NFormItem>
          <NFormItem label="SEO 关键词">
            <NInput v-model:value="model.seoKeywords" placeholder="多个关键词用英文逗号分隔" />
          </NFormItem>
          <NFormItem label="SEO 描述">
            <NInput v-model:value="model.seoDescription" type="textarea" :rows="2" />
          </NFormItem>
          <NSpace :size="24">
            <NFormItem label="状态">
              <NRadioGroup v-model:value="model.status">
                <NRadioButton :value="1">启用</NRadioButton>
                <NRadioButton :value="0">停用</NRadioButton>
              </NRadioGroup>
            </NFormItem>
            <NFormItem label="排序（越小越靠前）">
              <NInputNumber v-model:value="model.sortOrder" :min="0" class="w-150px" />
            </NFormItem>
          </NSpace>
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
