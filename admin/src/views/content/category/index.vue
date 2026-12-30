<script setup lang="ts">
import { computed, h, onMounted, reactive, ref } from 'vue';
import type { DataTableColumns, FormInst, FormRules } from 'naive-ui';
import { NButton, NPopconfirm, NSpace, NSwitch, NTag } from 'naive-ui';
import { createCategory, deleteCategory, fetchCategoryTree, updateCategory } from '@/service/api/cms';
import type { Category, CategoryChannel } from '@/service/api/cms';
import { excludeCategorySubtree, toCategoryOptions } from '@/utils/cms';

defineOptions({ name: 'ContentCategory' });

const loading = ref(false);
const tree = ref<Category[]>([]);
const channelFilter = ref<CategoryChannel | null>(null);

const displayedTree = computed(() => {
  if (!channelFilter.value) return tree.value;
  return tree.value.filter(item => item.channel === channelFilter.value);
});

const expandedKeys = ref<number[]>([]);

function collectParentIds(list: Category[]): number[] {
  return list.flatMap(item => (item.children?.length ? [item.id, ...collectParentIds(item.children)] : []));
}

async function loadData() {
  loading.value = true;
  const { data, error } = await fetchCategoryTree();
  loading.value = false;
  if (!error && data) {
    tree.value = data;
    expandedKeys.value = collectParentIds(data);
  }
}

// ---------------- 抽屉表单 ----------------
const drawerVisible = ref(false);
const saving = ref(false);
const editingId = ref<number | null>(null);
const formRef = ref<FormInst | null>(null);

const model = reactive({
  parentId: 0,
  channel: 'article' as CategoryChannel,
  name: '',
  slug: '',
  summary: '',
  cover: '',
  seoTitle: '',
  seoKeywords: '',
  seoDescription: '',
  sortOrder: 0,
  status: 1
});

const rules: FormRules = {
  name: { required: true, message: '请填写栏目名称', trigger: ['input', 'blur'] },
  slug: {
    pattern: /^[a-z0-9][a-z0-9_-]*$/,
    message: '只能由小写字母、数字、中划线、下划线组成',
    trigger: ['input', 'blur']
  }
};

/** 上级栏目下拉：仅同频道，且编辑时排除自己及子孙 */
const parentOptions = computed(() => {
  const channelTree = tree.value
    .filter(item => item.channel === model.channel)
    .map(item => {
      const stripChannel = (list: Category[]): Category[] =>
        list.map(c => ({
          ...c,
          children: c.children ? stripChannel(c.children) : undefined
        }));
      return { ...item, children: item.children ? stripChannel(item.children) : undefined };
    });
  const filtered = excludeCategorySubtree(channelTree, editingId.value);
  return [{ label: '顶级栏目（无上级）', value: 0, key: 0 }, ...toCategoryOptions(filtered)];
});

function handleAdd(parent?: Category) {
  editingId.value = null;
  model.parentId = parent ? parent.id : 0;
  model.channel = parent ? parent.channel : channelFilter.value || 'article';
  model.name = '';
  model.slug = '';
  model.summary = '';
  model.cover = '';
  model.seoTitle = '';
  model.seoKeywords = '';
  model.seoDescription = '';
  model.sortOrder = 0;
  model.status = 1;
  drawerVisible.value = true;
  formRef.value?.restoreValidation();
}

function handleEdit(row: Category) {
  editingId.value = row.id;
  model.parentId = row.parentId;
  model.channel = row.channel;
  model.name = row.name;
  model.slug = row.slug;
  model.summary = row.summary;
  model.cover = row.cover;
  model.seoTitle = row.seoTitle;
  model.seoKeywords = row.seoKeywords;
  model.seoDescription = row.seoDescription;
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
  const { error } = editingId.value ? await updateCategory(editingId.value, payload) : await createCategory(payload);
  saving.value = false;
  if (!error) {
    window.$message?.success(editingId.value ? '修改成功' : '新增成功');
    drawerVisible.value = false;
    loadData();
  }
}

async function handleToggleStatus(row: Category) {
  const next = row.status === 1 ? 0 : 1;
  const { error } = await updateCategory(row.id, { ...row, children: undefined, status: next });
  if (!error) {
    row.status = next;
    window.$message?.success(next === 1 ? '已启用' : '已停用');
  }
}

async function handleDelete(row: Category) {
  const { error } = await deleteCategory(row.id);
  if (!error) {
    window.$message?.success('删除成功');
    loadData();
  }
}

const columns: DataTableColumns<Category> = [
  { title: '栏目名称', key: 'name', minWidth: 220, ellipsis: { tooltip: true } },
  {
    title: '频道',
    key: 'channel',
    width: 100,
    render: row => h(NTag, { size: 'small', bordered: false, type: row.channel === 'product' ? 'success' : 'info' }, () => (row.channel === 'product' ? '产品' : '文章'))
  },
  {
    title: '别名 slug',
    key: 'slug',
    width: 140,
    render: row => row.slug || h('span', { class: 'text-#c0c4cc' }, '-')
  },
  { title: '内容数', key: 'contentCount', width: 80 },
  { title: '排序', key: 'sortOrder', width: 70 },
  {
    title: '状态',
    key: 'status',
    width: 80,
    render: row =>
      h(NSwitch, {
        value: row.status === 1,
        size: 'small',
        onUpdateValue: () => handleToggleStatus(row)
      })
  },
  {
    title: '操作',
    key: 'action',
    width: 200,
    fixed: 'right',
    render: row =>
      h(NSpace, { size: 2 }, () => [
        ...(row.parentId === 0
          ? [h(NButton, { size: 'tiny', quaternary: true, type: 'primary', onClick: () => handleAdd(row) }, () => '新增子栏目')]
          : []),
        h(NButton, { size: 'tiny', quaternary: true, type: 'primary', onClick: () => handleEdit(row) }, () => '编辑'),
        h(
          NPopconfirm,
          { onPositiveClick: () => handleDelete(row) },
          {
            trigger: () => h(NButton, { size: 'tiny', quaternary: true, type: 'error' }, () => '删除'),
            default: () => '确定删除该栏目吗？存在子栏目或内容时无法删除'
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
          <NRadioGroup v-model:value="channelFilter">
            <NRadioButton :value="null">全部频道</NRadioButton>
            <NRadioButton value="article">文章频道</NRadioButton>
            <NRadioButton value="product">产品频道</NRadioButton>
          </NRadioGroup>
          <NButton @click="loadData">刷新</NButton>
        </NSpace>
        <NButton type="primary" @click="handleAdd()">
          <template #icon><span class="i-mdi:plus"></span></template>
          新增顶级栏目
        </NButton>
      </div>
    </NCard>

    <NCard :bordered="false" class="card-wrapper">
      <NAlert type="info" :bordered="false" class="mb-12px">
        栏目支持无限层级：文章频道用于新闻资讯，产品频道用于产品管理。每个栏目可设置别名 slug，前台通过
        <code class="rounded bg-#eef4fb px-1">/list/slug</code> 访问，模板里用
        <code class="rounded bg-#eef4fb px-1">{cms:categorylist}</code> 输出。
      </NAlert>
      <NDataTable
        :loading="loading"
        :columns="columns"
        :data="displayedTree"
        :expanded-row-keys="expandedKeys"
        @update:expanded-row-keys="expandedKeys = $event"
        :row-key="(row: Category) => row.id"
        :scroll-x="900"
        :children-key="'children'"
      />
    </NCard>

    <NDrawer v-model:show="drawerVisible" :width="620" placement="right">
      <NDrawerContent :title="editingId ? '编辑栏目' : '新增栏目'" closable>
        <NForm ref="formRef" :model="model" :rules="rules" label-placement="top">
          <NFormItem label="所属频道">
            <NRadioGroup v-model:value="model.channel">
              <NRadioButton value="article">文章频道（新闻资讯）</NRadioButton>
              <NRadioButton value="product">产品频道（产品中心）</NRadioButton>
            </NRadioGroup>
          </NFormItem>
          <NFormItem label="上级栏目">
            <NTreeSelect
              v-model:value="model.parentId"
              :options="parentOptions"
              default-expand-all
              placeholder="选择上级栏目"
              class="w-full"
            />
          </NFormItem>
          <NFormItem path="name" label="栏目名称">
            <NInput v-model:value="model.name" placeholder="例如：公司动态" maxlength="100" show-count />
          </NFormItem>
          <NFormItem path="slug" label="栏目别名 slug（选填，用于前台 URL）">
            <NInput v-model:value="model.slug" placeholder="例如：company，前台地址 /list/company" />
          </NFormItem>
          <NFormItem label="栏目简介">
            <NInput v-model:value="model.summary" type="textarea" :rows="2" maxlength="500" />
          </NFormItem>
          <NFormItem label="栏目封面图（选填）">
            <ImageUploader v-model:model-value="model.cover" width="200px" height="110px" />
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
          <NCollapse>
            <NCollapseItem title="SEO 设置（选填）" name="seo">
              <NFormItem label="SEO 标题">
                <NInput v-model:value="model.seoTitle" placeholder="留空则使用“栏目名称 - 网站名称”" />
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
