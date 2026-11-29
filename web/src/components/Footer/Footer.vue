<script setup lang="ts">
import { ref } from 'vue'
import { RouterLink } from 'vue-router'
import { useAuthStore } from '@/modules/Auth/auth.store'
import FeedbackModal from '@/modules/Core/Feedback/FeedbackModal.vue'

const authStore = useAuthStore()
const year = new Date().getFullYear()
const version = __APP_VERSION__

const isFeedbackModalOpen = ref(false)

const openFeedbackModal = () => {
  isFeedbackModalOpen.value = true
}

const closeFeedbackModal = () => {
  isFeedbackModalOpen.value = false
}

</script>

<template>
  <footer class="app-footer">
    <nav class="footer-nav">
      <!-- GAUCHE -->
      <div class="footer-left">
        <RouterLink to="/">
          <small>© {{ year }} Tools</small>
        </RouterLink>
      </div>

      <!-- CENTRE -->
      <ul class="footer-links">
        <li>
          <RouterLink to="/privacy-policy">Confidentialité</RouterLink>
        </li>
        <li>
          <RouterLink to="/terms-of-service">Conditions</RouterLink>
        </li>
      </ul>

      <!-- DROITE -->
      <div class="footer-right">
        <RouterLink to="/downloads" class="app-version-link">
          <span class="app-version">{{ version }}</span>
        </RouterLink>

        <button
          v-if="authStore.isAuthenticated"
          class="icon-button"
          aria-label="Feedback"
          @click="openFeedbackModal"
        >
          <i class="fa-solid fa-bug" aria-hidden="true"></i>
        </button>
      </div>
    </nav>

    <FeedbackModal v-if="isFeedbackModalOpen" @close="closeFeedbackModal" />
  </footer>
</template>

<style scoped>
.app-footer {
  width: 100%;
  padding: 0.35rem 0.75rem;
  margin-top: auto;
  border-top: 1px solid var(--pico-muted-border-color);
  color: var(--pico-color);
  background-color: var(--pico-card-background-color);
}

/* Mobile first : une seule ligne compacte, le footer reste affiché en permanence. */
.footer-nav {
  display: flex;
  flex-direction: row;
  justify-content: space-between;
  gap: 0.5rem;
  align-items: center;
  font-size: 0.8rem;
}

.footer-links {
  display: flex;
  gap: 0.75rem;
  padding: 0;
  margin: 0;
}

/* Pico donne un padding aux `nav li` : il doublait la hauteur du footer sur mobile. */
.footer-links li {
  list-style: none;
  padding: 0;
}

.footer-right {
  display: flex;
  align-items: center;
  gap: 0.75rem;
  color: var(--pico-primary);
}

.app-version {
  font-size: 0.75rem;
  color: var(--pico-muted-color);
}

.app-version-link {
  text-decoration: none;
}

.app-version-link:hover .app-version {
  color: var(--pico-primary);
}

.icon-button {
  width: 2rem;
  height: 2rem;

  display: inline-flex;
  align-items: center;
  justify-content: center;

  padding: 0;
  border: 0;
  background: transparent;
  cursor: pointer;

  color: inherit;
  line-height: 1;
}

.icon-button > i {
  display: block;
  color: currentColor;
}

.icon-button:hover {
  color: var(--pico-muted-color);
}

/* Desktop */
@media (min-width: 640px) {
  .app-footer {
    padding: 1rem;
  }

  .footer-nav {
    font-size: inherit;
  }

  .footer-links li {
    padding: var(--pico-nav-element-spacing-vertical) var(--pico-nav-element-spacing-horizontal);
  }

  .footer-links {
    position: absolute;
    left: 50%;
    transform: translateX(-50%);
  }
}
</style>
