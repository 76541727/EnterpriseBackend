<script setup lang="ts">
import { onMounted, reactive, ref } from 'vue';
import { fetchSiteSettings, saveSiteSettings } from '@/service/api/cms';
import type { SiteSetting } from '@/service/api/cms';

defineOptions({ name: 'SiteSetting' });

interface FieldDef {
  key: string;
  label: string;
  type?: 'text' | 'textarea' | 'image';
  placeholder?: string;
  tip?: string;
  rows?: number;
}

interface SectionDef {
  group: string;
  title: string;
  fields: FieldDef[];
}

const sections: SectionDef[] = [
  {
    group: 'basic',
    title: '基本设置',
    fields: [
      { key: 'site_name', label: '网站名称', placeholder: '例如：蓝海工业气体物联网' },
      { key: 'site_logo', label: '网站 Logo', type: 'image', tip: '建议尺寸 240×72，透明底 PNG/SVG' },
      { key: 'site_favicon', label: '站点图标 Favicon', type: 'image', tip: '建议 32×32 的 ico/png' },
      { key: 'site_url', label: '网站域名', placeholder: 'https://www.example.com' },
      { key: 'copyright', label: '版权信息', placeholder: '© 2026 公司名称 版权所有' }
    ]
  },
  {
    group: 'seo',
    title: 'SEO 优化',
    fields: [
      { key: 'seo_title', label: '首页标题', placeholder: '首页 <title>，留空则使用网站名称', tip: '建议 30 字以内，包含核心关键词' },
      { key: 'seo_keywords', label: '首页关键词', type: 'textarea', rows: 2, placeholder: '多个关键词用英文逗号分隔' },
      { key: 'seo_description', label: '首页描述', type: 'textarea', rows: 3, placeholder: '建议 80~120 字，概括网站主营业务' }
    ]
  },
  {
    group: 'code',
    title: '统计与备案',
    fields: [
      { key: 'icp_no', label: 'ICP 备案号', placeholder: '鄂ICP备XXXXXXXX号-1' },
      { key: 'police_no', label: '公安备案号', placeholder: '鄂公网安备 XXXXXXXXXXXXXX 号' },
      { key: 'analytics_code', label: '流量统计代码', type: 'textarea', rows: 5, placeholder: '粘贴百度统计 / CNZZ 等统计代码（含 <script> 标签）', tip: '原样输出到前台页面底部，支持完整 HTML/JS 片段' }
    ]
  },
  {
    group: 'contact',
    title: '联系方式',
    fields: [
      { key: 'contact_company', label: '公司全称' },
      { key: 'contact_phone', label: '联系电话' },
      { key: 'contact_mobile', label: '手机' },
      { key: 'contact_email', label: '邮箱' },
      { key: 'contact_address', label: '联系地址' },
      { key: 'contact_hours', label: '工作时间' }
    ]
  }
];

const activeTab = ref('basic');
const loading = ref(false);
const saving = ref(false);
const values = reactive<Record<string, string>>({});

function initValues(rows: SiteSetting[]) {
  const map = new Map(rows.map(row => [row.settingKey, row.settingValue]));
  sections.forEach(section => {
    section.fields.forEach(field => {
      values[field.key] = map.get(field.key) ?? '';
    });
  });
}

async function loadData() {
  loading.value = true;
  const { data, error } = await fetchSiteSettings();
  loading.value = false;
  if (!error && data) initValues(data);
}

async function handleSave() {
  saving.value = true;
  const items = sections.flatMap(section =>
    section.fields.map(field => ({
      settingKey: field.key,
      settingValue: values[field.key] ?? '',
      settingGroup: section.group
    }))
  );
  const { error } = await saveSiteSettings(items);
  saving.value = false;
  if (!error) {
    window.$message?.success('保存成功，前台刷新后生效');
  }
}

onMounted(loadData);
</script>

<template>
  <div class="flex-col-stretch gap-16px">
    <NCard :bordered="false" class="card-wrapper" :content-style="{ padding: '16px 24px' }">
      <div class="flex-y-center justify-between flex-wrap gap-12px">
        <div>
          <h2 class="m-0 text-18px font-600">网站设置</h2>
          <p class="mt-4px mb-0 text-13px text-#6b7280">
            网站名称、Logo、SEO、统计代码、ICP 备案号等常用设置，保存后前台模板通过
            <code class="rounded bg-#f3f4f6 px-1">{cms:site name="xxx"/}</code> 标签读取
          </p>
        </div>
        <NButton type="primary" :loading="saving" @click="handleSave">保存全部设置</NButton>
      </div>
    </NCard>

    <NCard :bordered="false" class="card-wrapper">
      <NSpin :show="loading">
        <NTabs v-model:value="activeTab" type="line" animated>
          <NTabPane v-for="section in sections" :key="section.group" :name="section.group" :tab="section.title">
            <NForm label-placement="left" label-width="130" :show-feedback="false" class="mt-8px max-w-820px">
              <NFormItem v-for="field in section.fields" :key="field.key" :label="field.label">
                <div class="w-full">
                  <ImageUploader
                    v-if="field.type === 'image'"
                    v-model:model-value="values[field.key]"
                    width="220px"
                    height="88px"
                  />
                  <NInput
                    v-else-if="field.type === 'textarea'"
                    v-model:value="values[field.key]"
                    type="textarea"
                    :rows="field.rows || 3"
                    :placeholder="field.placeholder"
                    :input-props="field.key === 'analytics_code' ? { style: 'font-family: Consolas, Monaco, monospace; font-size: 12px' } : undefined"
                  />
                  <NInput v-else v-model:value="values[field.key]" :placeholder="field.placeholder" clearable />
                  <div v-if="field.tip" class="mt-4px text-12px text-#9ca3af">{{ field.tip }}</div>
                </div>
              </NFormItem>
            </NForm>
          </NTabPane>
        </NTabs>
      </NSpin>
    </NCard>
  </div>
</template>

<style scoped></style>
