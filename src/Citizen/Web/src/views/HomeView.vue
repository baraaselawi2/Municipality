<script setup lang="ts">
import { onMounted } from 'vue'
import { initialize, session, signIn, signOut } from '../auth/session'
import { config } from '../config'

onMounted(initialize)
</script>

<template>
  <section v-if="!session.ready" class="card">Loading…</section>

  <template v-else>
    <section class="card">
      <h2>Backend</h2>
      <p v-if="session.apiReachable">
        API reachable at <code>{{ config.apiOrigin }}</code>, {{ session.grantedPolicyCount }}
        permission grants returned for this session.
      </p>
      <p v-else class="error">{{ session.error }}</p>
    </section>

    <section v-if="!session.isAuthenticated" class="card">
      <h2>Sign in</h2>
      <p>
        Report a city issue or follow one you have already submitted. Sign in with your citizen
        account to continue.
      </p>
      <button type="button" :disabled="!session.apiReachable" @click="signIn">Sign in</button>
    </section>

    <section v-else class="card">
      <h2>Signed in</h2>
      <dl class="facts">
        <dt>Account</dt>
        <dd>{{ session.profile?.userName ?? 'unknown' }}</dd>
        <dt>Display name</dt>
        <dd>{{ session.profile?.name || 'not set' }}</dd>
        <dt>Email</dt>
        <dd>{{ session.profile?.email || 'not set' }}</dd>
        <dt>Roles</dt>
        <dd>
          <span v-for="role in session.profile?.roles ?? []" :key="role" class="chip">{{ role }}</span>
          <span v-if="(session.profile?.roles ?? []).length === 0">none</span>
        </dd>
      </dl>

      <h3>Citizen permissions granted by the server</h3>
      <p v-if="session.grantedPolicies.length === 0" class="error">
        None. The Citizen role has not been granted to this account.
      </p>
      <ul v-else class="permissions">
        <li v-for="permission in session.grantedPolicies" :key="permission">
          <code>{{ permission }}</code>
        </li>
      </ul>

      <button type="button" @click="signOut">Sign out</button>
    </section>
  </template>
</template>
