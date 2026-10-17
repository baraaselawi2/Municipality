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
        Issue triage, team assignment, resolution verification and support requests are handled
        here. Sign in with a staff account to continue.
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

      <h3>Administrative permissions granted by the server</h3>
      <p class="note">
        Listed for orientation only. Every use case re-checks the permission on the server; hiding
        or showing a control here never grants or removes access.
      </p>
      <p v-if="session.grantedPolicies.length === 0" class="error">
        None. This account holds no staff role with administrative permissions.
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
