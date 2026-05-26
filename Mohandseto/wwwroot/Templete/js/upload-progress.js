(function () {
  "use strict";

  var imageMaxEdge = 1920;
  var imageQuality = 0.78;
  var largeVideoWarningBytes = 100 * 1024 * 1024;

  function formatBytes(bytes) {
    if (!bytes) return "0 MB";
    var mb = bytes / (1024 * 1024);
    return mb >= 1 ? mb.toFixed(1) + " MB" : Math.round(bytes / 1024) + " KB";
  }

  function setStatus(container, message, type) {
    var alert = container.querySelector("[data-upload-status]");
    if (!alert) return;

    alert.className = "alert mt-3 upload-status alert-" + (type || "info");
    alert.textContent = message;
    alert.hidden = false;
  }

  function setProgress(container, percent) {
    var bar = container.querySelector("[data-upload-progress-bar]");
    var value = Math.max(0, Math.min(100, Math.round(percent || 0)));
    if (!bar) return;

    bar.style.width = value + "%";
    bar.setAttribute("aria-valuenow", value);
    bar.textContent = value + "%";
  }

  function getTotalFileSize(form) {
    return Array.from(form.querySelectorAll('input[type="file"]')).reduce(function (total, input) {
      return total + Array.from(input.files || []).reduce(function (sum, file) {
        return sum + file.size;
      }, 0);
    }, 0);
  }

  function getBaseFileName(fileName) {
    return (fileName || "image").replace(/\.[^/.]+$/, "").replace(/[^\w-]+/g, "-");
  }

  function canvasToBlob(canvas, type, quality) {
    return new Promise(function (resolve) {
      canvas.toBlob(resolve, type, quality);
    });
  }

  function loadImage(file) {
    if ("createImageBitmap" in window) {
      return createImageBitmap(file);
    }

    return new Promise(function (resolve, reject) {
      var img = new Image();
      var url = URL.createObjectURL(file);
      img.onload = function () {
        URL.revokeObjectURL(url);
        resolve(img);
      };
      img.onerror = function () {
        URL.revokeObjectURL(url);
        reject(new Error("Unable to load image"));
      };
      img.src = url;
    });
  }

  async function compressImage(file) {
    if (!file || !file.type || !file.type.startsWith("image/")) return file;
    if (file.type === "image/gif" || file.type === "image/svg+xml") return file;

    var image = await loadImage(file);
    var width = image.width;
    var height = image.height;
    var scale = Math.min(1, imageMaxEdge / Math.max(width, height));
    var targetWidth = Math.max(1, Math.round(width * scale));
    var targetHeight = Math.max(1, Math.round(height * scale));
    var canvas = document.createElement("canvas");
    canvas.width = targetWidth;
    canvas.height = targetHeight;

    var ctx = canvas.getContext("2d", { alpha: false });
    ctx.drawImage(image, 0, 0, targetWidth, targetHeight);

    if (typeof image.close === "function") {
      image.close();
    }

    var blob = await canvasToBlob(canvas, "image/webp", imageQuality);
    var extension = ".webp";

    if (!blob) {
      blob = await canvasToBlob(canvas, "image/jpeg", imageQuality);
      extension = ".jpg";
    }

    if (!blob || blob.size >= file.size) {
      return file;
    }

    return new File([blob], getBaseFileName(file.name) + extension, {
      type: blob.type,
      lastModified: Date.now()
    });
  }

  function ensurePreview(input) {
    var preview = input.parentElement && input.parentElement.querySelector(".upload-file-preview");
    if (!preview) {
      preview = document.createElement("div");
      preview.className = "upload-file-preview mt-2";
      preview.style.border = "1px solid #d9e4f5";
      preview.style.borderRadius = "8px";
      preview.style.padding = ".65rem";
      preview.style.background = "#f7fbff";
      preview.style.display = "none";
      input.insertAdjacentElement("afterend", preview);
    }
    return preview;
  }

  function renderFilePreview(input) {
    var file = input.files && input.files[0];
    var preview = ensurePreview(input);

    if (!file) {
      preview.style.display = "none";
      preview.innerHTML = "";
      return;
    }

    var details = '<strong>' + file.name + '</strong><br><span>الحجم: ' + formatBytes(file.size) + '</span><br><span>النوع: ' + (file.type || "غير معروف") + '</span>';

    if (file.type && file.type.startsWith("image/")) {
      var url = URL.createObjectURL(file);
      preview.innerHTML = '<img src="' + url + '" alt="معاينة الصورة" style="width:100%;max-width:180px;height:110px;object-fit:cover;border-radius:6px;margin-bottom:.5rem;">' + details;
      preview.querySelector("img").onload = function () {
        URL.revokeObjectURL(url);
      };
    } else if (file.type && file.type.startsWith("video/")) {
      preview.innerHTML = '<div style="font-weight:700;color:#2A6BC1;margin-bottom:.35rem;">ملف فيديو جاهز للرفع</div>' + details;
    } else {
      preview.innerHTML = details;
    }

    preview.style.display = "block";
  }

  async function buildOptimizedFormData(form, container) {
    var formData = new FormData(form);
    var originalTotal = getTotalFileSize(form);
    var optimizedTotal = originalTotal;
    var compressedImages = 0;
    var videoWarnings = [];
    var fileInputs = Array.from(form.querySelectorAll('input[type="file"]'));

    for (var i = 0; i < fileInputs.length; i++) {
      var input = fileInputs[i];
      var file = input.files && input.files[0];
      if (!file || !input.name) continue;

      if (file.type && file.type.startsWith("image/")) {
        setStatus(container, "جاري ضغط الصور قبل الرفع...", "info");
        var optimizedFile = await compressImage(file);
        if (optimizedFile !== file) {
          compressedImages++;
          optimizedTotal = optimizedTotal - file.size + optimizedFile.size;
          formData.set(input.name, optimizedFile, optimizedFile.name);
        }
      }

      if (file.type && file.type.startsWith("video/") && file.size > largeVideoWarningBytes) {
        videoWarnings.push(file.name + " (" + formatBytes(file.size) + ")");
      }
    }

    if (compressedImages > 0) {
      setStatus(
        container,
        "تم ضغط " + compressedImages + " صورة. الحجم قبل الضغط: " + formatBytes(originalTotal) + "، وبعده تقريباً: " + formatBytes(optimizedTotal),
        "success"
      );
    }

    if (videoWarnings.length > 0) {
      setStatus(
        container,
        "تنبيه: الفيديو كبير وقد يستغرق وقتاً حسب سرعة الإنترنت: " + videoWarnings.join(", "),
        "warning"
      );
    }

    return { formData: formData, totalSize: optimizedTotal };
  }

  function resetSubmit(form, submitButton) {
    form.dataset.uploading = "false";
    submitButton.disabled = false;
    submitButton.textContent = submitButton.dataset.originalText || "حفظ";
  }

  function initUploadForm(form) {
    var container = form.querySelector("[data-upload-progress]");
    var submitButton = form.querySelector('[type="submit"]');
    if (!container || !submitButton) return;

    form.querySelectorAll('input[type="file"]').forEach(function (input) {
      input.addEventListener("change", function () {
        renderFilePreview(input);
      });
    });

    window.addEventListener("offline", function () {
      setStatus(container, "انقطع الاتصال بالإنترنت. لا تغلق الصفحة، وسيظهر خطأ لو توقف الرفع.", "warning");
    });

    window.addEventListener("online", function () {
      setStatus(container, "عاد الاتصال بالإنترنت. يمكنك إعادة المحاولة إذا لم يكتمل الرفع.", "success");
    });

    form.addEventListener("submit", async function (event) {
      event.preventDefault();

      if (!navigator.onLine) {
        setStatus(container, "لا يوجد اتصال بالإنترنت الآن. تحقق من الشبكة ثم أعد المحاولة.", "danger");
        return;
      }

      if (typeof $ !== "undefined" && $.validator && !$(form).valid()) {
        setStatus(container, "من فضلك راجع الحقول المطلوبة قبل بدء الرفع.", "warning");
        return;
      }

      if (form.dataset.uploading === "true") {
        return;
      }

      if (typeof $ !== "undefined" && $("#descriptionEditor").length && $("#descriptionEditor").data("trumbowyg")) {
        $("#descriptionEditor").trumbowyg("syncCode");
      }

      var xhr = new XMLHttpRequest();
      var optimized;

      form.dataset.uploading = "true";
      submitButton.disabled = true;
      submitButton.dataset.originalText = submitButton.textContent;
      submitButton.textContent = "جاري التجهيز...";
      container.hidden = false;
      setProgress(container, 0);

      try {
        optimized = await buildOptimizedFormData(form, container);
      } catch (error) {
        resetSubmit(form, submitButton);
        setStatus(container, "لم نستطع ضغط الصور على هذا الجهاز. جرب صوراً أصغر أو أعد المحاولة.", "danger");
        return;
      }

      submitButton.textContent = "جاري الرفع...";
      setStatus(container, "بدأ رفع الملفات. الحجم التقريبي: " + formatBytes(optimized.totalSize), "info");

      xhr.upload.addEventListener("progress", function (event) {
        if (!event.lengthComputable) {
          setStatus(container, "جاري الرفع... لم يتمكن المتصفح من حساب النسبة بدقة.", "info");
          return;
        }

        var percent = (event.loaded / event.total) * 100;
        setProgress(container, percent);
        setStatus(container, "تم رفع " + formatBytes(event.loaded) + " من " + formatBytes(event.total), "info");
      });

      xhr.addEventListener("load", function () {
        resetSubmit(form, submitButton);

        if (xhr.status >= 200 && xhr.status < 400) {
          var responseUrl = new URL(xhr.responseURL || window.location.href, window.location.href);
          var actionUrl = new URL(form.action, window.location.href);

          if (responseUrl.pathname.toLowerCase() === actionUrl.pathname.toLowerCase()) {
            document.open();
            document.write(xhr.responseText);
            document.close();
            return;
          }

          setProgress(container, 100);
          setStatus(container, "تم رفع الملفات بنجاح. جاري فتح الصفحة التالية...", "success");
          window.location.href = xhr.responseURL || "/";
          return;
        }

        setStatus(container, "لم يكتمل الرفع. تحقق من البيانات وحجم الملفات ثم أعد المحاولة.", "danger");
      });

      xhr.addEventListener("error", function () {
        resetSubmit(form, submitButton);
        setStatus(container, "فشل الاتصال أثناء الرفع. غالباً حدث انقطاع في الشبكة، أعد المحاولة عند استقرار الإنترنت.", "danger");
      });

      xhr.addEventListener("abort", function () {
        resetSubmit(form, submitButton);
        setStatus(container, "تم إيقاف الرفع قبل اكتماله.", "warning");
      });

      xhr.open((form.method || "POST").toUpperCase(), form.action, true);
      xhr.setRequestHeader("X-Requested-With", "XMLHttpRequest");
      xhr.send(optimized.formData);
    });
  }

  document.addEventListener("DOMContentLoaded", function () {
    document.querySelectorAll("form.js-upload-progress-form").forEach(initUploadForm);
  });
})();
