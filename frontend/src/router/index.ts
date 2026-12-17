import { createRouter, createWebHistory } from 'vue-router'
import AboutPage from '../pages/AboutPage.vue'
import FilesPage from '../pages/FilesPage.vue'
import OverviewPage from '../pages/OverviewPage.vue'
import SettingsPage from '../pages/SettingsPage.vue'

const router = createRouter({
  history: createWebHistory('/__management/'),
  routes: [
    {
      path: '/',
      name: 'overview',
      component: OverviewPage,
      meta: { title: 'Overview', subtitle: 'Server status and runtime summary' }
    },
    {
      path: '/files',
      name: 'files',
      component: FilesPage,
      meta: { title: 'Files', subtitle: 'Browse files in the shared root' }
    },
    {
      path: '/settings',
      name: 'settings',
      component: SettingsPage,
      meta: { title: 'Settings', subtitle: 'Read-only server configuration' }
    },
    {
      path: '/about',
      name: 'about',
      component: AboutPage,
      meta: { title: 'About', subtitle: 'Version and runtime details' }
    }
  ]
})

export default router
