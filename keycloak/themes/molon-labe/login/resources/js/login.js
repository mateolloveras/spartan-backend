// Solo ayuda de interfaz: avisa campos vacíos y evita el doble envío. La validación real es del servidor.
(() => {
  const form = document.getElementById('kc-form-login');
  if (!form) return;

  const username = document.getElementById('username');
  const password = document.getElementById('password');
  const alertBox = document.getElementById('ml-alert');
  const button = document.getElementById('kc-login');

  const markInvalid = (input, invalid) => {
    if (!input) return;
    if (invalid) {
      input.setAttribute('aria-invalid', 'true');
      input.setAttribute('aria-describedby', 'ml-alert');
    } else {
      input.removeAttribute('aria-invalid');
      input.removeAttribute('aria-describedby');
    }
  };

  // En captura sobre document: corre antes que authChecker, que al enviar corta el control de sesión
  document.addEventListener(
    'submit',
    (event) => {
      if (event.target !== form) return;

      if (form.dataset.sending) {
        event.preventDefault();
        event.stopPropagation();
        return;
      }

      const noUsername = !!username && !username.value.trim();
      const noPassword = !password.value;

      if (noUsername || noPassword) {
        event.preventDefault();
        event.stopPropagation();
        const key = noUsername && noPassword ? 'missingBoth' : noUsername ? 'missingUsername' : 'missingPassword';
        alertBox.classList.remove('ml-alert--info', 'ml-alert--warning', 'ml-alert--success');
        alertBox.classList.add('ml-alert--error');
        alertBox.textContent = form.dataset[key];
        markInvalid(username, noUsername);
        markInvalid(password, noPassword);
        (noUsername ? username : password).focus();
        return;
      }

      form.dataset.sending = 'true';
      button.disabled = true;
    },
    true,
  );

  // Al volver con "atrás" el botón puede venir deshabilitado. En la primera carga no se toca un envío en curso
  window.addEventListener('pageshow', (event) => {
    if (!event.persisted && form.dataset.sending) return;
    delete form.dataset.sending;
    button.disabled = false;
  });
})();
