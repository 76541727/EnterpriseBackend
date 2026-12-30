<script setup lang="ts">
import { h, onMounted, reactive, ref } from 'vue';
import type { DataTableColumns, FormInst, FormRules } from 'naive-ui';
import { NButton, NImage, NPopconfirm, NSpace, NTag } from 'naive-ui';
import { createBanner, deleteBanner, fetchBannerGroups, fetchBanners, updateBanner } from '@/service/api/cms';
import type { Banner } from '@/service/api/cms';
import { resolveAssetUrl } from '@/utils/cms';

defineOptions({ name: 'OperationBanner' });

const loading = ref(false);
const list = ref<Banner[]>([]);
const groups = ref<string[]>([]);
const query = reactive({
  groupCode: null as string | null,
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

async function loadGroups() {
  const { data, error } = await fetchBannerGroups();
  if (!error && data) groups.value = data;
}

async function loadData() {
  loading.value = true;
  const { data, error } = await fetchBanners({
    page: pagination.page,
    pageSize: pagination.pageSize,
    groupCode: query.groupCode || undefined,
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
  query.groupCode = null;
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
  groupCode: 'home',
  title: '',
  subtitle: '',
  image: '',
  linkUrl: '',
  target: '_self' as '_self' | '_blank',
  sortOrder: 0,
  status: 1,
  startAt: null as string | null,
  endAt: null as string | null
});

const rules: FormRules = {
  groupCode: { required: true, message: '请填写广告位标识', trigger: ['input', 'blur'] },
  image: { required: true, message: '请上传 Banner 图片', trigger: ['change', 'blur'] }
};

const groupOptions = ref<{ label: string; value: string }[]>([]);

function handleAdd() {
  editingId.value = null;
  model.groupCode = query.groupCode || 'home';
  model.title = '';
  model.subtitle = '';
  model.image = '';
  model.linkUrl = '';
  model.target = '_self';
  model.sortOrder = 0;
  model.status = 1;
  model.startAt = null;
  model.endAt = null;
  drawerVisible.value = true;
  formRef.value?.restoreValidation();
}

function handleEdit(row: Banner) {
  editingId.value = row.id;
  model.groupCode = row.groupCode;
  model.title = row.title;
  model.subtitle = row.subtitle;
  model.image = row.image;
  model.linkUrl = row.linkUrl;
  model.target = row.target === '_blank' ? '_blank' : '_self';
  model.sortOrder = row.sortOrder;
  model.status = row.status;
  model.startAt = row.startAt;
  model.endAt = row.endAt;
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
  const payload: Partial<Banner> = {
    ...model,
    startAt: model.startAt || null,
    endAt: model.endAt || null
  };
  const { error } = editingId.value ? await updateBanner(editingId.value, payload) : await createBanner(payload);
  saving.value = false;
  if (!error) {
    window.$message?.success(editingId.value ? '修改成功' : '新增成功');
    drawerVisible.value = false;
    loadGroups();
    loadData();
  }
}

async function handleDelete(row: Banner) {
  const { error } = await deleteBanner(row.id);
  if (!error) {
    window.$message?.success('删除成功');
    loadData();
  }
}

const columns: DataTableColumns<Banner> = [
  { title: 'ID', key: 'id', width: 64 },
  {
    title: '图片',
    key: 'image',
    width: 150,
    render: row =>
      row.image
        ? h(NImage, { src: resolveAssetUrl(row.image), width: 120, height: 56, objectFit: 'cover', style: 'border-radius: 6px' })
        : h('span', { class: 'text-#c0c4cc' }, '无')
  },
  { title: '标题', key: 'title', minWidth: 160, ellipsis: { tooltip: true } },
  {
    title: '广告位',
    key: 'groupCode',
    width: 110,
    render: row => h(NTag, { size: 'small', bordered: false, type: 'info' }, () => row.groupCode)
  },
  { title: '链接地址', key: 'linkUrl', minWidth: 160, ellipsis: { tooltip: true } },
  {
    title: '投放时间',
    key: 'period',
    width: 180,
    render: row => h('span', { class: 'text-12px text-#6b7280' }, row.startAt || row.endAt ? `${row.startAt || '不限'} ~ ${row.endAt || '不限'}` : '长期')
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
            default: () => '确定删除该 Banner 吗？'
          }
        )
      ])
  }
];

onMounted(() => {
  loadGroups();
  loadData();
});
</script>

<template>
  <div class="flex-col-stretch gap-16px">
    <NCard :bordered="false" class="card-wrapper" :content-style="{ padding: '16px 20px' }">
      <div class="flex-y-center justify-between flex-wrap gap-12px">
        <NSpace>
          <NSelect
            v-model:value="query.groupCode"
            :options="groups.map(g => ({ label: g, value: g }))"
            placeholder="全部广告位"
            clearable
            class="w-150px"
          />
          <NInput v-model:value="query.keyword" placeholder="搜索标题 / 副标题" clearable class="w-200px" @keyup.enter="handleSearch" />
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
          新增 Banner
        </NButton>
      </div>
    </NCard>

    <NCard :bordered="false" class="card-wrapper">
      <NAlert type="info" :bordered="false" class="mb-12px">
        Banner 按「广告位分组」投放，前台模板用
        <code class="rounded bg-#eef4fb px-1">{cms:banner group="home"}...{/cms:banner}</code>
        循环输出；设置了开始/结束时间后仅在投放期内显示。
      </NAlert>
      <NDataTable
        remote
        :loading="loading"
        :columns="columns"
        :data="list"
        :pagination="pagination"
        :row-key="(row: Banner) => row.id"
        :scroll-x="1050"
      />
    </NCard>

    <NDrawer v-model:show="drawerVisible" :width="620" placement="right">
      <NDrawerContent :title="editingId ? '编辑 Banner' : '新增 Banner'" closable>
        <NForm ref="formRef" :model="model" :rules="rules" label-placement="top">
          <NGrid :cols="2" :x-gap="16">
            <NFormItem path="groupCode" label="广告位分组">
              <NAutoComplete
                v-model:value="model.groupCode"
                :options="groupOptions"
                placeholder="如：home（首页轮播）"
                @focus="groupOptions = groups.map(g => ({ label: g, value: g }))"
              />
            </NFormItem>
            <NFormItem label="排序（越小越靠前）">
              <NInputNumber v-model:value="model.sortOrder" :min="0" class="w-full" />
            </NFormItem>
          </NGrid>
          <NFormItem path="image" label="Banner 图片">
            <ImageUploader v-model:model-value="model.image" width="320px" height="150px" />
          </NFormItem>
          <NFormItem label="标题">
            <NInput v-model:value="model.title" placeholder="图片上的主标题（可选）" maxlength="200" />
          </NFormItem>
          <NFormItem label="副标题">
            <NInput v-model:value="model.subtitle" placeholder="副标题（可选）" maxlength="300" />
          </NFormItem>
          <NFormItem label="跳转链接">
            <NInput v-model:value="model.linkUrl" placeholder="如：/list/products 或 https://..." maxlength="500" />
          </NFormItem>
          <NGrid :cols="3" :x-gap="16">
            <NFormItem label="打开方式">
              <NRadioGroup v-model:value="model.target">
                <NRadioButton value="_self">当前窗口</NRadioButton>
                <NRadioButton value="_blank">新窗口</NRadioButton>
              </NRadioGroup>
            </NFormItem>
            <NFormItem label="状态">
              <NRadioGroup v-model:value="model.status">
                <NRadioButton :value="1">启用</NRadioButton>
                <NRadioButton :value="0">停用</NRadioButton>
              </NRadioGroup>
            </NFormItem>
          </NGrid>
          <NGrid :cols="2" :x-gap="16">
            <NFormItem label="开始时间（留空立即生效）">
              <NDatePicker
                v-model:formatted-value="model.startAt"
                type="datetime"
                value-format="yyyy-MM-dd HH:mm:ss"
                clearable
                class="w-full"
              />
            </NFormItem>
            <NFormItem label="结束时间（留空长期有效）">
              <NDatePicker
                v-model:formatted-value="model.endAt"
                type="datetime"
                value-format="yyyy-MM-dd HH:mm:ss"
                clearable
                class="w-full"
              />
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
