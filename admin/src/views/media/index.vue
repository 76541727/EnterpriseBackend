<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue';
import type { UploadCustomRequestOptions } from 'naive-ui';
import { NButton, NCheckbox, NEmpty, NImage, NInput, NPagination, NPopconfirm, NSelect, NSpace, NSpin, NTag, NUpload } from 'naive-ui';
import { batchDeleteUploads, deleteUpload, fetchUploads, uploadFile } from '@/service/api/cms';
import type { UploadRecord } from '@/service/api/cms';
import { formatSize, resolveAssetUrl } from '@/utils/cms';

defineOptions({ name: 'MediaLibrary' });

const IMAGE_EXTS = ['jpg', 'jpeg', 'png', 'gif', 'webp', 'svg', 'ico', 'bmp'];
const ACCEPT = '.jpg,.jpeg,.png,.gif,.webp,.svg,.ico,.bmp,.pdf';

const loading = ref(false);
const uploadingCount = ref(0);
const list = ref<UploadRecord[]>([]);
const selectedIds = ref<number[]>([]);

const query = reactive({
  keyword: '',
  type: ''
});

const typeOptions = [
  { label: '全部类型', value: '' },
  { label: '图片', value: 'image' },
  { label: '文档', value: 'doc' },
  { label: '其他', value: 'other' }
];

const pagination = reactive({
  page: 1,
  pageSize: 20,
  itemCount: 0,
  onChange: (page: number) => {
    pagination.page = page;
    loadData();
  },
  onUpdatePageSize: (size: number) => {
    pagination.pageSize = size;
    pagination.page = 1;
    loadData();
  }
});

const hasSelected = computed(() => selectedIds.value.length > 0);

function isImage(ext?: string) {
  return IMAGE_EXTS.includes((ext || '').toLowerCase());
}

async function loadData() {
  loading.value = true;
  const { data, error } = await fetchUploads({
    page: pagination.page,
    pageSize: pagination.pageSize,
    keyword: query.keyword || undefined,
    type: query.type || undefined
  });
  loading.value = false;
  if (!error && data) {
    list.value = data.records;
    pagination.itemCount = data.total;
    // 清掉当前页已不存在的选中项
    const pageIds = new Set(data.records.map(it => it.id));
    selectedIds.value = selectedIds.value.filter(id => pageIds.has(id));
  }
}

function handleSearch() {
  pagination.page = 1;
  selectedIds.value = [];
  loadData();
}

function handleReset() {
  query.keyword = '';
  query.type = '';
  handleSearch();
}

function toggleSelect(item: UploadRecord, checked: boolean) {
  if (checked) {
    if (!selectedIds.value.includes(item.id)) selectedIds.value = [...selectedIds.value, item.id];
  } else {
    selectedIds.value = selectedIds.value.filter(id => id !== item.id);
  }
}

const allChecked = computed(() => list.value.length > 0 && list.value.every(it => selectedIds.value.includes(it.id)));

function toggleSelectAll(checked: boolean) {
  selectedIds.value = checked ? list.value.map(it => it.id) : [];
}

// ---------------- 上传 ----------------
async function handleUpload(options: UploadCustomRequestOptions) {
  const raw = options.file.file;
  if (!raw) {
    options.onError();
    return;
  }
  uploadingCount.value += 1;
  options.onProgress({ percent: 30 });
  const { error } = await uploadFile(raw);
  uploadingCount.value -= 1;
  if (error) {
    options.onError();
    return;
  }
  options.onProgress({ percent: 100 });
  options.onFinish();
  window.$message?.success(`上传成功：${options.file.name}`);
  pagination.page = 1;
  loadData();
}

// ---------------- 操作 ----------------
function absoluteUrl(item: UploadRecord) {
  try {
    return new URL(resolveAssetUrl(item.url), window.location.origin).href;
  } catch {
    return resolveAssetUrl(item.url);
  }
}

async function copyUrl(item: UploadRecord) {
  const text = absoluteUrl(item);
  try {
    await navigator.clipboard.writeText(text);
    window.$message?.success('已复制文件地址');
  } catch {
    // http 环境下 clipboard 不可用，退化为临时 textarea
    const ta = document.createElement('textarea');
    ta.value = text;
    ta.style.position = 'fixed';
    ta.style.opacity = '0';
    document.body.appendChild(ta);
    ta.select();
    const ok = document.execCommand('copy');
    document.body.removeChild(ta);
    if (ok) window.$message?.success('已复制文件地址');
    else window.$message?.error('复制失败，请手动复制地址栏链接');
  }
}

function openFile(item: UploadRecord) {
  window.open(resolveAssetUrl(item.url), '_blank');
}

async function handleDelete(item: UploadRecord) {
  const { error } = await deleteUpload(item.id);
  if (!error) {
    window.$message?.success('已删除');
    selectedIds.value = selectedIds.value.filter(id => id !== item.id);
    if (list.value.length === 1 && pagination.page > 1) pagination.page -= 1;
    loadData();
  }
}

async function handleBatchDelete() {
  if (!selectedIds.value.length) return;
  const ids = [...selectedIds.value];
  const { error, data } = await batchDeleteUploads(ids);
  if (!error) {
    window.$message?.success(`已删除 ${data?.count ?? ids.length} 个文件`);
    selectedIds.value = [];
    loadData();
  }
}

onMounted(loadData);
</script>

<template>
  <div class="h-full flex-col-stretch gap-12px">
    <NCard :bordered="false" class="card-wrapper">
      <div class="flex flex-wrap items-center justify-between gap-12px">
        <NSpace>
          <NInput
            v-model:value="query.keyword"
            placeholder="文件名 / 扩展名"
            clearable
            class="w-220px"
            @keyup.enter="handleSearch"
          >
            <template #prefix>
              <span class="i-mdi:magnify text-16px text-#9ca3af"></span>
            </template>
          </NInput>
          <NSelect v-model:value="query.type" :options="typeOptions" class="w-130px" />
          <NButton type="primary" @click="handleSearch">查询</NButton>
          <NButton @click="handleReset">重置</NButton>
        </NSpace>
        <NSpace>
          <NButton v-if="hasSelected" type="error" secondary @click="handleBatchDelete">
            <template #icon>
              <span class="i-mdi:delete-outline"></span>
            </template>
            删除所选（{{ selectedIds.length }}）
          </NButton>
          <NButton @click="loadData">
            <template #icon>
              <span class="i-mdi:refresh"></span>
            </template>
            刷新
          </NButton>
          <NUpload
            multiple
            :show-file-list="false"
            :custom-request="handleUpload"
            :disabled="uploadingCount > 0"
            :accept="ACCEPT"
          >
            <NButton type="primary" :loading="uploadingCount > 0">
              <template #icon>
                <span class="i-mdi:cloud-upload-outline"></span>
              </template>
              {{ uploadingCount > 0 ? `上传中（${uploadingCount}）` : '上传文件' }}
            </NButton>
          </NUpload>
        </NSpace>
      </div>

      <div class="mt-10px text-13px text-#6b7280">
        共 {{ pagination.itemCount }} 个文件，支持 jpg / png / gif / webp / svg / ico / bmp / pdf，单个文件不超过 10MB。
        删除记录时会同时清理磁盘文件，被文章封面、产品图引用的文件请谨慎删除。
      </div>
    </NCard>

    <NCard :bordered="false" class="card-wrapper flex-1">
      <NSpin :show="loading">
        <template v-if="list.length">
          <div class="mb-12px flex items-center">
            <NCheckbox :checked="allChecked" @update:checked="toggleSelectAll">全选本页</NCheckbox>
          </div>
          <div class="grid gap-16px grid-cols-[repeat(auto-fill,minmax(220px,1fr))]">
            <div
              v-for="item in list"
              :key="item.id"
              class="relative overflow-hidden rounded-8px border border-#e5e7eb bg-#fff transition-shadow hover:shadow-[0_4px_16px_rgba(15,23,42,0.08)]"
              :class="selectedIds.includes(item.id) ? 'border-primary ring-1 ring-primary' : ''"
            >
              <div class="absolute left-8px top-8px z-2">
                <NCheckbox
                  :checked="selectedIds.includes(item.id)"
                  @update:checked="(checked: boolean) => toggleSelect(item, checked)"
                />
              </div>
              <div class="relative h-150px flex items-center justify-center overflow-hidden bg-#f3f4f6">
                <NImage
                  v-if="isImage(item.ext)"
                  :src="resolveAssetUrl(item.url)"
                  :img-props="{ style: 'width: 100%; height: 150px; object-fit: cover; display: block;' }"
                  object-fit="cover"
                />
                <div v-else class="flex flex-col items-center gap-6px cursor-pointer" @click="openFile(item)">
                  <span class="i-mdi:file-document-outline text-44px text-#9ca3af"></span>
                  <NTag size="small" :bordered="false">{{ (item.ext || 'file').toUpperCase() }}</NTag>
                </div>
              </div>
              <div class="p-10px">
                <div class="truncate text-14px font-500" :title="item.originalName || item.fileName">
                  {{ item.originalName || item.fileName }}
                </div>
                <div class="mt-4px flex items-center gap-6px text-12px text-#6b7280">
                  <span>{{ formatSize(item.sizeBytes) }}</span>
                  <span>·</span>
                  <span>{{ item.createdAt || '-' }}</span>
                </div>
                <div class="mt-8px flex items-center justify-between">
                  <div class="flex items-center gap-2px">
                    <NButton size="tiny" quaternary type="primary" @click="copyUrl(item)">复制链接</NButton>
                    <NButton size="tiny" quaternary @click="openFile(item)">打开</NButton>
                  </div>
                  <NPopconfirm @positive-click="handleDelete(item)">
                    <template #trigger>
                      <NButton size="tiny" quaternary type="error">删除</NButton>
                    </template>
                    确定删除该文件？磁盘文件也会一并删除，且不可恢复。
                  </NPopconfirm>
                </div>
              </div>
            </div>
          </div>
          <div class="mt-16px flex justify-end">
            <NPagination
              v-model:page="pagination.page"
              :page-size="pagination.pageSize"
              :page-sizes="[12, 20, 40, 80]"
              :item-count="pagination.itemCount"
              show-size-picker
              @update:page="pagination.onChange"
              @update:page-size="pagination.onUpdatePageSize"
            />
          </div>
        </template>
        <div v-else class="py-60px">
          <NEmpty :description="query.keyword || query.type ? '没有符合条件的文件' : '暂无上传记录，点击右上角「上传文件」开始'">
            <template #icon>
              <span class="i-mdi:image-multiple-outline text-48px text-#c0c4cc"></span>
            </template>
          </NEmpty>
        </div>
      </NSpin>
    </NCard>
  </div>
</template>
