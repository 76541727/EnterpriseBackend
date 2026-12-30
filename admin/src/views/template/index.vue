<script setup lang="ts">
import { computed, nextTick, onMounted, reactive, ref, watch } from 'vue';
import type { FormInst, FormRules } from 'naive-ui';
import {
  createTemplate,
  deleteTemplate,
  fetchAllSinglePages,
  fetchArticles,
  fetchCategoryTree,
  fetchProducts,
  fetchTemplate,
  fetchTemplates,
  fetchTemplateTags,
  previewTemplate,
  updateTemplate
} from '@/service/api/cms';
import type { TemplateItem, TagGroup } from '@/service/api/cms';
import { flattenCategoryMap, resolvePreviewHtml } from '@/utils/cms';

defineOptions({ name: 'TemplateManage' });

const loading = ref(false);
const templates = ref<TemplateItem[]>([]);
const tags = ref<TagGroup[]>([]);
const currentId = ref<number | null>(null);
const content = ref('');
const saving = ref(false);
const previewing = ref(false);
const previewHtml = ref('');
const editorRef = ref<HTMLTextAreaElement | null>(null);
const sampleId = ref<number | null>(null);
const sampleOptions = ref<{ label: string; value: number }[]>([]);

const current = computed(() => templates.value.find(item => item.id === currentId.value) || null);

const templateOptions = computed(() =>
  templates.value.map(item => ({ label: `${item.name}（${item.code}）`, value: item.id }))
);

const sampleLabel = computed(() => {
  const code = current.value?.code || '';
  if (code === 'list_article' || code === 'list_product') return '预览栏目';
  if (code === 'detail_article') return '预览文章';
  if (code === 'detail_product') return '预览产品';
  if (code === 'single') return '预览单页面';
  return '';
});

async function loadTemplates(selectId?: number) {
  loading.value = true;
  const { data, error } = await fetchTemplates();
  loading.value = false;
  if (!error && data) {
    templates.value = data;
    const target = selectId ?? currentId.value ?? data.find(t => t.code === 'index')?.id ?? data[0]?.id ?? null;
    if (target) {
      await handleSelect(target);
    }
  }
}

async function handleSelect(id: number) {
  const { data, error } = await fetchTemplate(id);
  if (error || !data) return;
  currentId.value = data.id;
  content.value = data.content || '';
  sampleId.value = null;
  previewHtml.value = '';
  await loadSampleOptions(data.code);
  await handlePreview();
}

/** 不同模板类型可选的样例数据 */
async function loadSampleOptions(code: string) {
  sampleOptions.value = [];
  if (code === 'list_article' || code === 'list_product') {
    const channel = code === 'list_product' ? 'product' : 'article';
    const { data } = await fetchCategoryTree(channel);
    if (data) {
      const map = flattenCategoryMap(data);
      sampleOptions.value = Array.from(map.values()).map(c => ({ label: c.name, value: c.id }));
    }
  } else if (code === 'detail_article') {
    const { data } = await fetchArticles({ page: 1, pageSize: 50 });
    if (data) sampleOptions.value = data.records.map(a => ({ label: a.title, value: a.id }));
  } else if (code === 'detail_product') {
    const { data } = await fetchProducts({ page: 1, pageSize: 50 });
    if (data) sampleOptions.value = data.records.map(p => ({ label: p.name, value: p.id }));
  } else if (code === 'single') {
    const { data } = await fetchAllSinglePages();
    if (data) sampleOptions.value = data.map(p => ({ label: p.title, value: p.id }));
  }
}

async function handlePreview() {
  if (!current.value) return;
  previewing.value = true;
  const { data, error } = await previewTemplate(current.value.code, content.value, sampleId.value);
  previewing.value = false;
  if (!error && data) {
    previewHtml.value = resolvePreviewHtml(data.html);
  }
}

async function handleSave() {
  if (!current.value) return;
  saving.value = true;
  const { error } = await updateTemplate(current.value.id, {
    code: current.value.code,
    name: current.value.name,
    fileName: current.value.fileName,
    description: current.value.description,
    status: current.value.status,
    content: content.value
  });
  saving.value = false;
  if (!error) {
    window.$message?.success('模板已保存，前台刷新即可看到效果');
    const keep = current.value.id;
    const { data } = await fetchTemplates();
    if (data) templates.value = data;
    currentId.value = keep;
  }
}

/** 在光标位置插入标签文本 */
function insertTag(tag: string) {
  const el = editorRef.value;
  if (!el) {
    content.value += tag;
    return;
  }
  const start = el.selectionStart ?? content.value.length;
  const end = el.selectionEnd ?? start;
  content.value = content.value.slice(0, start) + tag + content.value.slice(end);
  nextTick(() => {
    el.focus();
    const pos = start + tag.length;
    el.setSelectionRange(pos, pos);
  });
}

// ---------------- 新增 / 删除模板 ----------------
const modalVisible = ref(false);
const creating = ref(false);
const createFormRef = ref<FormInst | null>(null);
const createModel = reactive({
  code: '',
  name: '',
  fileName: '',
  description: '',
  status: 1
});
const createRules: FormRules = {
  code: [
    { required: true, message: '请填写模板标识', trigger: ['input', 'blur'] },
    { pattern: /^[a-zA-Z][a-zA-Z0-9_]{0,49}$/, message: '以字母开头，仅限字母、数字、下划线', trigger: ['input', 'blur'] }
  ],
  name: { required: true, message: '请填写模板名称', trigger: ['input', 'blur'] }
};

function openCreate() {
  createModel.code = '';
  createModel.name = '';
  createModel.fileName = '';
  createModel.description = '';
  createModel.status = 1;
  modalVisible.value = true;
  createFormRef.value?.restoreValidation();
}

async function handleCreate() {
  try {
    await createFormRef.value?.validate();
  } catch {
    return;
  }
  creating.value = true;
  const { data, error } = await createTemplate({
    ...createModel,
    fileName: createModel.fileName || `${createModel.code}.html`,
    content: ''
  });
  creating.value = false;
  if (!error && data) {
    window.$message?.success('模板已创建');
    modalVisible.value = false;
    await loadTemplates(data.id);
  }
}

async function handleDelete() {
  if (!current.value) return;
  const target = current.value;
  window.$dialog?.warning({
    title: '删除模板',
    content: `确定删除模板「${target.name}（${target.code}）」吗？删除后前台引用该模板的页面将无法正常显示。`,
    positiveText: '删除',
    negativeText: '取消',
    onPositiveClick: async () => {
      const { error } = await deleteTemplate(target.id);
      if (!error) {
        window.$message?.success('删除成功');
        currentId.value = null;
        await loadTemplates();
      }
    }
  });
}

function handleKeydown(e: KeyboardEvent) {
  if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 's') {
    e.preventDefault();
    handleSave();
  }
}

onMounted(async () => {
  const tagsRes = await fetchTemplateTags();
  if (tagsRes.data) tags.value = tagsRes.data;
  await loadTemplates();
});

watch(sampleId, () => {
  handlePreview();
});
</script>

<template>
  <div class="flex-col-stretch gap-16px">
    <NCard :bordered="false" class="card-wrapper" :content-style="{ padding: '16px 20px' }">
      <div class="flex-y-center justify-between flex-wrap gap-12px">
        <NSpace :size="12" align="center">
          <NSelect
            :value="currentId"
            :options="templateOptions"
            placeholder="选择模板"
            class="w-280px"
            @update:value="handleSelect"
          />
          <NSelect
            v-if="sampleOptions.length"
            v-model:value="sampleId"
            :options="sampleOptions"
            :placeholder="sampleLabel || '预览样例'"
            clearable
            filterable
            class="w-220px"
          />
          <span v-if="current" class="text-12px text-#9ca3af">
            前台地址：/ {{ current.code === 'index' ? '' : current.code.startsWith('list') ? 'list/栏目' : current.code.startsWith('detail_article') ? 'article/ID' : current.code.startsWith('detail_product') ? 'product/ID' : current.code === 'single' ? 'page/{code}' : current.code === 'search' ? 'search?keyword=' : '（片段，被 include 引用）' }}
          </span>
        </NSpace>
        <NSpace>
          <NButton @click="openCreate">
            <template #icon><span class="i-mdi:plus"></span></template>
            新增模板
          </NButton>
          <NButton type="error" secondary :disabled="!current" @click="handleDelete">删除</NButton>
          <NButton :loading="previewing" @click="handlePreview">
            <template #icon><span class="i-mdi:eye-outline"></span></template>
            预览
          </NButton>
          <NButton type="primary" :loading="saving" :disabled="!current" @click="handleSave">
            <template #icon><span class="i-mdi:content-save-outline"></span></template>
            保存模板
          </NButton>
        </NSpace>
      </div>
    </NCard>

    <div class="template-workbench">
      <NCard :bordered="false" class="card-wrapper workbench-editor" :content-style="{ padding: '12px 16px', display: 'flex', flexDirection: 'column', gap: '8px', height: '100%' }">
        <div class="flex-y-center justify-between">
          <div class="text-14px font-600">
            {{ current?.name || '未选择模板' }}
            <span class="ml-6px text-12px font-normal text-#9ca3af">{{ current?.code }}</span>
          </div>
          <span class="text-12px text-#9ca3af">{{ content.length }} 字符 · Ctrl+S 保存</span>
        </div>
        <textarea
          ref="editorRef"
          v-model="content"
          class="code-editor"
          spellcheck="false"
          placeholder="在这里编写模板 HTML，使用 {cms:xxx} 标签调用数据，例如：{cms:site name=&quot;site_name&quot;/}"
          @keydown="handleKeydown"
        ></textarea>
      </NCard>

      <NCard :bordered="false" class="card-wrapper workbench-preview" :content-style="{ padding: '12px 12px', display: 'flex', flexDirection: 'column', gap: '8px', height: '100%' }">
        <div class="flex-y-center justify-between">
          <div class="text-14px font-600">实时预览</div>
          <NTag size="small" :bordered="false" type="info">预览使用当前编辑器内容，未保存也会渲染</NTag>
        </div>
        <div class="preview-wrap">
          <iframe v-if="previewHtml" :srcdoc="previewHtml" class="preview-frame" title="模板预览"></iframe>
          <NEmpty v-else description="点击「预览」查看渲染效果" class="pt-60px" />
        </div>
      </NCard>
    </div>

    <NCard :bordered="false" class="card-wrapper" title="CMS 标签速查（点击标签插入到光标处）">
      <NCollapse :default-expanded-names="['站点与公共']">
        <NCollapseItem v-for="group in tags" :key="group.name" :title="group.name" :name="group.name">
          <div class="flex-col gap-8px">
            <div
              v-for="item in group.items"
              :key="item.tag"
              class="tag-item"
              @click="insertTag(item.tag)"
            >
              <code class="tag-code">{{ item.tag }}</code>
              <span class="tag-desc">{{ item.desc }}</span>
            </div>
          </div>
        </NCollapseItem>
      </NCollapse>
    </NCard>

    <NModal v-model:show="modalVisible" preset="card" title="新增模板" class="w-520px" :bordered="false">
      <NForm ref="createFormRef" :model="createModel" :rules="createRules" label-placement="top">
        <NFormItem path="code" label="模板标识 code（创建后不可修改）">
          <NInput v-model:value="createModel.code" placeholder="如：part_sidebar、index、list_article" />
        </NFormItem>
        <NFormItem path="name" label="模板名称">
          <NInput v-model:value="createModel.name" placeholder="如：公共侧边栏" />
        </NFormItem>
        <NFormItem label="文件名（选填）">
          <NInput v-model:value="createModel.fileName" placeholder="默认与 code 相同，如 part_sidebar.html" />
        </NFormItem>
        <NFormItem label="说明（选填）">
          <NInput v-model:value="createModel.description" type="textarea" :rows="2" />
        </NFormItem>
      </NForm>
      <template #footer>
        <NSpace justify="end">
          <NButton @click="modalVisible = false">取消</NButton>
          <NButton type="primary" :loading="creating" @click="handleCreate">创建</NButton>
        </NSpace>
      </template>
    </NModal>
  </div>
</template>

<style scoped>
.template-workbench {
  display: flex;
  gap: 16px;
  height: 640px;
}

.workbench-editor {
  flex: 1 1 50%;
  min-width: 0;
}

.workbench-preview {
  flex: 1 1 50%;
  min-width: 0;
}

.code-editor {
  flex: 1;
  width: 100%;
  min-height: 0;
  padding: 12px;
  border: 1px solid #e5e7eb;
  border-radius: 8px;
  outline: none;
  background: #fbfdff;
  color: #1f2937;
  font-family: Consolas, Monaco, 'Courier New', monospace;
  font-size: 13px;
  line-height: 1.6;
  resize: none;
  tab-size: 2;
}

.code-editor:focus {
  border-color: var(--primary-color, #18a058);
}

.preview-wrap {
  flex: 1;
  min-height: 0;
  overflow: hidden;
  border: 1px solid #e5e7eb;
  border-radius: 8px;
  background: #fff;
}

.preview-frame {
  width: 100%;
  height: 100%;
  border: 0;
}

.tag-item {
  display: flex;
  flex-wrap: wrap;
  align-items: baseline;
  gap: 4px 12px;
  padding: 8px 12px;
  border: 1px solid #eef0f3;
  border-radius: 8px;
  cursor: pointer;
  transition: all 0.15s;
}

.tag-item:hover {
  border-color: var(--primary-color, #18a058);
  background: #f6fbf8;
}

.tag-code {
  padding: 2px 6px;
  border-radius: 4px;
  background: #eef4fb;
  color: #1e4f8a;
  font-family: Consolas, Monaco, monospace;
  font-size: 12px;
  white-space: pre-wrap;
  word-break: break-all;
}

.tag-desc {
  flex: 1;
  min-width: 200px;
  color: #6b7280;
  font-size: 12px;
}

@media (max-width: 1100px) {
  .template-workbench {
    flex-direction: column;
    height: auto;
  }

  .workbench-editor,
  .workbench-preview {
    height: 480px;
  }
}
</style>
