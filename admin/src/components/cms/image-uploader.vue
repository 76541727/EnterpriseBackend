<script setup lang="ts">
import { ref } from 'vue';
import { uploadFile } from '@/service/api/cms';
import { resolveAssetUrl } from '@/utils/cms';

defineOptions({ name: 'ImageUploader' });

const props = withDefaults(
  defineProps<{
    /** 图片地址（/uploads/xxx 或 http 地址） */
    modelValue?: string;
    width?: string;
    height?: string;
    tip?: string;
  }>(),
  {
    modelValue: '',
    width: '160px',
    height: '100px',
    tip: ''
  }
);

const emit = defineEmits<{
  'update:modelValue': [value: string];
}>();

const inputRef = ref<HTMLInputElement | null>(null);
const uploading = ref(false);

function choose() {
  inputRef.value?.click();
}

async function handleChange(e: Event) {
  const input = e.target as HTMLInputElement;
  const file = input.files?.[0];
  input.value = '';
  if (!file) return;

  uploading.value = true;
  const { data, error } = await uploadFile(file);
  uploading.value = false;
  if (!error && data) {
    emit('update:modelValue', data.url);
  }
}
</script>

<template>
  <div class="cms-uploader" :style="{ width: props.width, height: props.height }">
    <template v-if="props.modelValue">
      <img class="cms-uploader__img" :src="resolveAssetUrl(props.modelValue)" alt="" />
      <div class="cms-uploader__mask">
        <NButton size="tiny" @click="choose">更换</NButton>
        <NButton size="tiny" type="error" ghost @click="emit('update:modelValue', '')">移除</NButton>
      </div>
    </template>
    <template v-else>
      <NSpin v-if="uploading" size="small" />
      <button v-else type="button" class="cms-uploader__empty" @click="choose">
        <span class="i-mdi:plus text-20px"></span>
        <span>上传图片</span>
      </button>
    </template>
    <input ref="inputRef" class="hidden" type="file" accept="image/*" @change="handleChange" />
    <span v-if="props.tip" class="cms-uploader__tip">{{ props.tip }}</span>
  </div>
</template>

<style scoped>
.cms-uploader {
  position: relative;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  overflow: hidden;
  border: 1px dashed #d9d9d9;
  border-radius: 8px;
  background: #fafafa;
  transition: border-color 0.2s;
}

.cms-uploader:hover {
  border-color: var(--primary-color, #18a058);
}

.cms-uploader__img {
  width: 100%;
  height: 100%;
  object-fit: cover;
}

.cms-uploader__empty {
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  gap: 4px;
  width: 100%;
  height: 100%;
  padding: 0;
  border: none;
  background: transparent;
  color: #8c8c8c;
  font-size: 12px;
  cursor: pointer;
}

.cms-uploader__mask {
  position: absolute;
  inset: 0;
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  background: rgb(0 0 0 / 45%);
  opacity: 0;
  transition: opacity 0.2s;
}

.cms-uploader:hover .cms-uploader__mask {
  opacity: 1;
}

.cms-uploader__tip {
  position: absolute;
  right: 0;
  bottom: 0;
  left: 0;
  padding: 1px 4px;
  background: rgb(0 0 0 / 40%);
  color: #fff;
  font-size: 11px;
  text-align: center;
}
</style>
