<script setup lang="ts">
import { h, onMounted, reactive, ref } from 'vue';
import type { DataTableColumns } from 'naive-ui';
import { NButton, NPopconfirm, NSpace, NTag } from 'naive-ui';
import { deleteMessage, fetchMessage, fetchMessages, replyMessage, setMessageStatus } from '@/service/api/cms';
import type { MessageItem } from '@/service/api/cms';

defineOptions({ name: 'OperationMessage' });

const loading = ref(false);
const list = ref<MessageItem[]>([]);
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
  prefix: (info: { itemCount: number }) => `共 ${info.itemCount} 条留言`,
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
  const { data, error } = await fetchMessages({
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

// ---------------- 查看 / 回复 ----------------
const drawerVisible = ref(false);
const saving = ref(false);
const current = ref<MessageItem | null>(null);
const replyText = ref('');

async function handleOpen(row: MessageItem) {
  current.value = row;
  replyText.value = row.reply || '';
  drawerVisible.value = true;
  if (row.status === 0) {
    const { error } = await setMessageStatus(row.id, 1);
    if (!error) {
      row.status = 1;
    }
  }
}

async function handleReply() {
  if (!current.value) return;
  saving.value = true;
  const { error } = await replyMessage(current.value.id, replyText.value.trim());
  saving.value = false;
  if (!error) {
    window.$message?.success('回复已保存');
    current.value.reply = replyText.value.trim();
    current.value.status = 1;
    current.value.repliedAt = new Date().toISOString();
    loadData();
  }
}

async function handleToggleRead(row: MessageItem) {
  const next = row.status === 0 ? 1 : 0;
  const { error } = await setMessageStatus(row.id, next);
  if (!error) {
    row.status = next;
  }
}

async function handleDelete(row: MessageItem) {
  const { error } = await deleteMessage(row.id);
  if (!error) {
    window.$message?.success('删除成功');
    drawerVisible.value = false;
    loadData();
  }
}

const columns: DataTableColumns<MessageItem> = [
  { title: 'ID', key: 'id', width: 64 },
  {
    title: '状态',
    key: 'status',
    width: 80,
    render: row => h(NTag, { size: 'small', bordered: false, type: row.status === 0 ? 'warning' : 'success' }, () => (row.status === 0 ? '未读' : '已读'))
  },
  { title: '姓名', key: 'name', width: 90, ellipsis: { tooltip: true } },
  { title: '联系电话', key: 'phone', width: 120 },
  { title: '公司', key: 'company', width: 140, ellipsis: { tooltip: true } },
  { title: '主题', key: 'subject', width: 150, ellipsis: { tooltip: true } },
  { title: '留言内容', key: 'content', minWidth: 200, ellipsis: { tooltip: true } },
  { title: '提交时间', key: 'createdAt', width: 165 },
  {
    title: '操作',
    key: 'action',
    width: 190,
    fixed: 'right',
    render: row =>
      h(NSpace, { size: 2 }, () => [
        h(NButton, { size: 'tiny', quaternary: true, type: 'primary', onClick: () => handleOpen(row) }, () => '查看 / 回复'),
        h(NButton, { size: 'tiny', quaternary: true, onClick: () => handleToggleRead(row) }, () => (row.status === 0 ? '标为已读' : '标为未读')),
        h(
          NPopconfirm,
          { onPositiveClick: () => handleDelete(row) },
          {
            trigger: () => h(NButton, { size: 'tiny', quaternary: true, type: 'error' }, () => '删除'),
            default: () => '确定删除该留言吗？'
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
          <NInput v-model:value="query.keyword" placeholder="搜索姓名 / 电话 / 公司 / 内容" clearable class="w-240px" @keyup.enter="handleSearch" />
          <NSelect
            v-model:value="query.status"
            class="w-120px"
            placeholder="状态"
            clearable
            :options="[
              { label: '未读', value: 0 },
              { label: '已读', value: 1 }
            ]"
          />
          <NButton type="primary" @click="handleSearch">查询</NButton>
          <NButton @click="handleReset">重置</NButton>
        </NSpace>
        <NButton @click="loadData">刷新</NButton>
      </div>
    </NCard>

    <NCard :bordered="false" class="card-wrapper">
      <NDataTable
        remote
        :loading="loading"
        :columns="columns"
        :data="list"
        :pagination="pagination"
        :row-key="(row: MessageItem) => row.id"
        :scroll-x="1150"
      />
    </NCard>

    <NDrawer v-model:show="drawerVisible" :width="560" placement="right">
      <NDrawerContent title="留言详情" closable>
        <template v-if="current">
          <NDescriptions :column="1" label-placement="left" bordered size="small">
            <NDescriptionsItem label="姓名">{{ current.name }}</NDescriptionsItem>
            <NDescriptionsItem label="联系电话">{{ current.phone || '-' }}</NDescriptionsItem>
            <NDescriptionsItem label="邮箱">{{ current.email || '-' }}</NDescriptionsItem>
            <NDescriptionsItem label="公司">{{ current.company || '-' }}</NDescriptionsItem>
            <NDescriptionsItem label="主题">{{ current.subject || '-' }}</NDescriptionsItem>
            <NDescriptionsItem label="提交时间">{{ current.createdAt }}</NDescriptionsItem>
            <NDescriptionsItem label="IP 地址">{{ current.ip || '-' }}</NDescriptionsItem>
            <NDescriptionsItem label="留言内容">
              <div class="whitespace-pre-wrap">{{ current.content }}</div>
            </NDescriptionsItem>
          </NDescriptions>

          <NDivider title-placement="left" class="text-14px">回复（仅后台记录，不会自动发送给访客）</NDivider>
          <NInput v-model:value="replyText" type="textarea" :rows="4" placeholder="填写跟进记录 / 回复内容" maxlength="1000" show-count />
          <div v-if="current.repliedAt" class="mt-6px text-12px text-#9ca3af">最近回复时间：{{ current.repliedAt }}</div>
        </template>
        <template #footer>
          <NSpace justify="end">
            <NButton @click="drawerVisible = false">关闭</NButton>
            <NButton type="primary" :loading="saving" @click="handleReply">保存回复</NButton>
          </NSpace>
        </template>
      </NDrawerContent>
    </NDrawer>
  </div>
</template>

<style scoped></style>
