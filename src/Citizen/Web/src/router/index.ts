import { createRouter, createWebHistory } from 'vue-router'
import CallbackView from '../views/CallbackView.vue'
import HomeView from '../views/HomeView.vue'

export const router = createRouter({
  history: createWebHistory(),
  routes: [
    { path: '/', name: 'home', component: HomeView },
    { path: '/authentication/callback', name: 'callback', component: CallbackView },
  ],
})
