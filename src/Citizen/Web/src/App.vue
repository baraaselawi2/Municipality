<script setup lang="ts">
import { config } from './config'
</script>

<template>
  <div class="shell">
    <header class="bar">
      <span class="title">{{ config.appName }}</span>
      <nav class="nav">
        <RouterLink to="/">Status</RouterLink>
      </nav>
    </header>
    <main class="content">
      <RouterView />
    </main>
  </div>
</template>
