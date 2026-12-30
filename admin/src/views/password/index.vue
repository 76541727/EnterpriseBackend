<script setup lang="ts">
import { reactive, ref } from 'vue';
import type { FormInst, FormRules } from 'naive-ui';
import { NButton, NSpace } from 'naive-ui';
import { fetchChangePassword } from '@/service/api/auth';
import { useAuthStore } from '@/store/modules/auth';

defineOptions({ name: 'PasswordPage' });

const authStore = useAuthStore();
const formRef = ref<FormInst | null>(null);
const saving = ref(false);

const model = reactive({
  oldPassword: '',
  newPassword: '',
  confirmPassword: ''
});

const rules: FormRules = {
  oldPassword: { required: true, message: '请填写原密码', trigger: ['input', 'blur'] },
  newPassword: [
    { required: true, message: '请填写新密码', trigger: ['input', 'blur'] },
    { min: 6, max: 50, message: '新密码长度需为 6 ~ 50 位', trigger: ['input', 'blur'] },
    {
      validator: (_rule, value: string) => {
        if (value && value === model.oldPassword) {
          return new Error('新密码不能与原密码相同');
        }
        return true;
      },
      trigger: ['input', 'blur']
    }
  ],
  confirmPassword: [
    { required: true, message: '请再次输入新密码', trigger: ['input', 'blur'] },
    {
      validator: (_rule, value: string) => {
        if (value && value !== model.newPassword) {
          return new Error('两次输入的新密码不一致');
        }
        return true;
      },
      trigger: ['input', 'blur']
    }
  ]
};

async function handleSubmit() {
  try {
    await formRef.value?.validate();
  } catch {
    return;
  }
  saving.value = true;
  const { error } = await fetchChangePassword(model.oldPassword, model.newPassword);
  saving.value = false;
  if (!error) {
    window.$dialog?.success({
      title: '密码已修改',
      content: '新密码已生效，请使用新密码重新登录。',
      positiveText: '重新登录',
      closable: false,
      maskClosable: false,
      closeOnEsc: false,
      onPositiveClick: () => {
        authStore.resetStore();
      }
    });
  }
}

function handleReset() {
  model.oldPassword = '';
  model.newPassword = '';
  model.confirmPassword = '';
  formRef.value?.restoreValidation();
}
</script>

<template>
  <div class="h-full flex-col-stretch gap-12px">
    <NCard :bordered="false" class="card-wrapper" title="修改密码">
      <div class="max-w-480px">
        <NAlert type="info" :bordered="false" class="mb-16px">
          当前登录账号：<b>{{ authStore.userInfo.userName }}</b>。为保障账号安全，建议使用字母、数字和符号组合的 8 位以上密码；修改成功后需重新登录。
        </NAlert>
        <NForm ref="formRef" :model="model" :rules="rules" label-placement="top" require-mark-placement="right-hanging">
          <NFormItem path="oldPassword" label="原密码">
            <NInput
              v-model:value="model.oldPassword"
              type="password"
              show-password-on="click"
              placeholder="请输入当前使用的密码"
              maxlength="50"
              @keyup.enter="handleSubmit"
            />
          </NFormItem>
          <NFormItem path="newPassword" label="新密码">
            <NInput
              v-model:value="model.newPassword"
              type="password"
              show-password-on="click"
              placeholder="6 ~ 50 位，不能与原密码相同"
              maxlength="50"
              @keyup.enter="handleSubmit"
            />
          </NFormItem>
          <NFormItem path="confirmPassword" label="确认新密码">
            <NInput
              v-model:value="model.confirmPassword"
              type="password"
              show-password-on="click"
              placeholder="请再次输入新密码"
              maxlength="50"
              @keyup.enter="handleSubmit"
            />
          </NFormItem>
          <NSpace :size="12" class="mt-8px">
            <NButton type="primary" :loading="saving" @click="handleSubmit">保存修改</NButton>
            <NButton :disabled="saving" @click="handleReset">清空</NButton>
          </NSpace>
        </NForm>
      </div>
    </NCard>
  </div>
</template>
