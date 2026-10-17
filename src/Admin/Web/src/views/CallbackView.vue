<script setup lang="ts">
import { onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { completeSignIn } from '../auth/session'

const router = useRouter()

onMounted(async () => {
  await completeSignIn()
  router.replace('/')
})
</script>

<template>
  <p>Completing sign-in…</p>
</template>
