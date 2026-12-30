<script setup lang="ts">
import { h, computed, onMounted, ref } from 'vue';
import { useRouter } from 'vue-router';
import type { DataTableColumns } from 'naive-ui';
import { NButton, NTag } from 'naive-ui';
import { fetchDashboardSummary } from '@/service/api/cms';
import type { DashboardSummary, MessageItem } from '@/service/api/cms';

defineOptions({ name: 'Home' });

const router = useRouter();
const loading = ref(false);
const summary = ref<DashboardSummary | null>(null);

const stats = computed(() => {
  const s = summary.value;
  if (!s) return [];
  return [
    { label: '文章总数', value: s.articleCount, sub: `已发布 ${s.articlePublishedCount}`, icon: 'i-mdi:newspaper-variant-outline', color: '#1e6fb8', to: '/content/article' },
    { label: '产品总数', value: s.productCount, sub: `栏目 ${s.categoryCount} 个`, icon: 'i-mdi:package-variant-closed', color: '#0f9d8a', to: '/content/product' },
    { label: '未读留言', value: s.messageUnreadCount, sub: `共 ${s.messageCount} 条`, icon: 'i-mdi:message-text-outline', color: '#e07a1f', to: '/operation/message' },
    { label: '模板数量', value: s.templateCount, sub: `单页面 ${s.singlePageCount} 个`, icon: 'i-mdi:code-braces-box', color: '#6b5bd2', to: '/template' },
    { label: 'Banner', value: s.bannerCount, sub: `友链 ${s.linkCount} 条`, icon: 'i-mdi:image-multiple-outline', color: '#c2417a', to: '/operation/banner' },
    { label: '文章总阅读', value: s.totalViewCount, sub: '累计浏览量', icon: 'i-mdi:eye-outline', color: '#3d7a3d', to: '/content/article' }
  ];
});

const messageColumns: DataTableColumns<MessageItem> = [
  { title: '姓名', key: 'name', width: 90, ellipsis: { tooltip: true } },
  { title: '联系电话', key: 'phone', width: 120 },
  { title: '留言内容', key: 'content', ellipsis: { tooltip: true } },
  { title: '时间', key: 'createdAt', width: 160 },
  {
    title: '状态',
    key: 'status',
    width: 80,
    render: row => h(NTag, { type: row.status === 0 ? 'warning' : 'success', size: 'small', bordered: false }, () => (row.status === 0 ? '未读' : '已读'))
  },
  {
    title: '',
    key: 'action',
    width: 70,
    render: row => h(NButton, { size: 'tiny', quaternary: true, type: 'primary', onClick: () => router.push('/operation/message') }, () => '查看')
  }
];

const quickActions = [
  { label: '写文章', icon: 'i-mdi:square-edit-outline', to: '/content/article' },
  { label: '发布产品', icon: 'i-mdi:plus-box-outline', to: '/content/product' },
  { label: '编辑模板', icon: 'i-mdi:code-tags', to: '/template' },
  { label: '站点设置', icon: 'i-mdi:cog-outline', to: '/site/setting' }
];

async function loadData() {
  loading.value = true;
  const { data, error } = await fetchDashboardSummary();
  loading.value = false;
  if (!error && data) summary.value = data;
}

onMounted(loadData);
</script>

<template>
  <div class="flex-col-stretch gap-16px">
    <NCard :bordered="false" class="card-wrapper" :content-style="{ padding: '20px 24px' }">
      <div class="flex-y-center justify-between flex-wrap gap-12px">
        <div>
          <h2 class="m-0 text-20px font-600">欢迎回来，{{ $t('route.home') }}</h2>
          <p class="mt-4px mb-0 text-14px text-#6b7280">企业网站 CMS 管理后台 · 在这里管理网站设置、内容、运营位与前台模板</p>
        </div>
        <NSpace>
          <NButton v-for="item in quickActions" :key="item.to" secondary type="primary" @click="router.push(item.to)">
            <template #icon>
              <span :class="item.icon"></span>
            </template>
            {{ item.label }}
          </NButton>
        </NSpace>
      </div>
    </NCard>

    <NSpin :show="loading">
      <NGrid :x-gap="16" :y-gap="16" cols="1 s:2 m:3" responsive="screen" item-responsive>
        <NGi v-for="item in stats" :key="item.label" span="1">
          <NCard :bordered="false" class="card-wrapper cursor-pointer" hoverable @click="router.push(item.to)">
            <div class="flex-y-center gap-14px">
              <div class="stat-icon" :style="{ backgroundColor: `${item.color}1a`, color: item.color }">
                <span :class="item.icon" class="text-24px"></span>
              </div>
              <div class="min-w-0">
                <div class="text-13px text-#6b7280">{{ item.label }}</div>
                <div class="text-24px font-600 leading-32px">{{ item.value }}</div>
                <div class="text-12px text-#9ca3af">{{ item.sub }}</div>
              </div>
            </div>
          </NCard>
        </NGi>
      </NGrid>

      <NGrid class="mt-16px" :x-gap="16" :y-gap="16" cols="1 m:3" responsive="screen" item-responsive>
        <NGi span="1 m:2">
          <NCard :bordered="false" class="card-wrapper" title="最新留言">
            <NDataTable
              :columns="messageColumns"
              :data="summary?.recentMessages || []"
              :bordered="false"
              :bottom-bordered="false"
              size="small"
              :row-key="(row: MessageItem) => row.id"
            />
          </NCard>
        </NGi>
        <NGi span="1 m:1">
          <NCard :bordered="false" class="card-wrapper" title="最近文章">
            <NList hoverable clickable>
              <NListItem v-for="item in summary?.recentArticles || []" :key="item.id" @click="router.push('/content/article')">
                <div class="min-w-0">
                  <div class="truncate text-14px">{{ item.title }}</div>
                  <div class="mt-2px text-12px text-#9ca3af">
                    {{ item.categoryName }} · {{ item.publishedAt }}
                    <NTag class="ml-6px" size="tiny" :type="item.status === 1 ? 'success' : 'default'" :bordered="false">
                      {{ item.status === 1 ? '已发布' : '草稿' }}
                    </NTag>
                  </div>
                </div>
              </NListItem>
              <NEmpty v-if="!(summary?.recentArticles || []).length" description="暂无文章" />
            </NList>
          </NCard>
        </NGi>
      </NGrid>
    </NSpin>
  </div>
</template>

<style scoped>
.stat-icon {
  display: flex;
  flex-shrink: 0;
  align-items: center;
  justify-content: center;
  width: 48px;
  height: 48px;
  border-radius: 12px;
}
</style>
