/**
 * Comments Manager - Handles all comment operations
 */
class CommentsManager {
    constructor(taskId, createUrl, updateUrl, deleteUrl) {
        this.taskId = taskId;
        this.createUrl = createUrl;
        this.updateUrl = updateUrl;
        this.deleteUrl = deleteUrl;
        this.comments = [];

        this.initializeEventListeners();
    }

    initializeEventListeners() {
        const addForm = document.getElementById('add-comment-form');
        if (addForm) {
            addForm.addEventListener('submit', (e) => this.handleAddComment(e));
        }

        const textarea = document.getElementById('comment-text');
        if (textarea) {
            textarea.addEventListener('input', (e) => this.updateCharCount(e.target));
        }
    }

    async loadComments() {
        const container = document.getElementById('comments-list');

        try {
            console.log('Loading comments for task:', this.taskId);
            console.log('Calling URL:', `/Task/GetComments?taskId=${this.taskId}`);

            const response = await fetch(`/Task/GetComments?taskId=${this.taskId}`);

            console.log('Response status:', response.status);
            console.log('Response ok:', response.ok);

            if (!response.ok) {
                throw new Error(`HTTP error! status: ${response.status}`);
            }

            const text = await response.text();
            console.log('Response text:', text);

            this.comments = JSON.parse(text);
            console.log('Parsed comments:', this.comments);

            this.renderComments();
        } catch (error) {
            console.error('Error loading comments:', error);
            console.error('Error stack:', error.stack);

            if (container) {
                container.innerHTML = `
                <div class="alert alert-danger">
                    <strong>Error loading comments:</strong> ${error.message}
                    <br><small>Check browser console for details</small>
                </div>
            `;
            }
        }
    }

    renderComments() {
        const container = document.getElementById('comments-list');
        const countBadge = document.getElementById('comment-count');

        if (!container) return;

        if (countBadge) {
            countBadge.textContent = this.comments.length;
        }

        container.innerHTML = '';

        if (this.comments.length === 0) {
            container.innerHTML = `
                <div class="text-center text-muted py-4">
                    <i class="bi bi-chat-left-text" style="font-size: 3rem;"></i>
                    <p class="mt-2">No comments yet. Be the first to comment!</p>
                </div>
            `;
            return;
        }

        this.comments.forEach(comment => {
            const commentEl = this.createCommentElement(comment);
            container.appendChild(commentEl);
        });
    }

    createCommentElement(comment) {
        const div = document.createElement('div');
        div.className = 'comment-item mb-3 p-3 border rounded';
        div.dataset.commentId = comment.id;

        const createdDate = new Date(comment.createdAt).toLocaleString();
        const updatedText = comment.updatedAt
            ? `<small class="text-muted">(edited ${new Date(comment.updatedAt).toLocaleString()})</small>`
            : '';

        div.innerHTML = `
            <div class="d-flex justify-content-between align-items-start mb-2">
                <div class="comment-header">
                    <strong class="text-primary">
                        <i class="bi bi-person-circle"></i> ${this.escapeHtml(comment.userName)}
                    </strong>
                    <small class="text-muted ms-2">${createdDate}</small>
                    ${updatedText}
                </div>
                ${this.renderCommentActions(comment)}
            </div>
            <div class="comment-body">
                <p class="mb-0 comment-text">${this.escapeHtml(comment.text)}</p>
            </div>
            ${this.renderEditForm(comment)}
        `;

        return div;
    }

    renderCommentActions(comment) {
        if (!comment.canEdit && !comment.canDelete) {
            return '';
        }

        let buttons = '<div class="comment-actions">';

        if (comment.canEdit) {
            buttons += `
                <button type="button" class="btn btn-sm btn-outline-primary me-1" 
                        onclick="commentsManager.startEdit(${comment.id})">
                    <i class="bi bi-pencil"></i> Edit
                </button>
            `;
        }

        if (comment.canDelete) {
            buttons += `
                <button type="button" class="btn btn-sm btn-outline-danger" 
                        onclick="commentsManager.deleteComment(${comment.id})">
                    <i class="bi bi-trash"></i> Delete
                </button>
            `;
        }

        buttons += '</div>';
        return buttons;
    }

    renderEditForm(comment) {
        if (!comment.canEdit) {
            return '';
        }

        // Get the anti-forgery token from the add comment form
        const tokenInput = document.querySelector('input[name="__RequestVerificationToken"]');
        const token = tokenInput ? tokenInput.value : '';

        return `
        <div class="edit-form mt-3" style="display: none;">
            <form class="edit-comment-form" data-comment-id="${comment.id}">
                <input type="hidden" name="__RequestVerificationToken" value="${token}" />
                <input type="hidden" name="Id" value="${comment.id}" />
                <input type="hidden" name="TaskId" value="${this.taskId}" />
                <div class="mb-2">
                    <textarea class="form-control" 
                              name="Text" 
                              rows="3" 
                              maxlength="2000"
                              required>${this.escapeHtml(comment.text)}</textarea>
                </div>
                <button type="submit" class="btn btn-sm btn-success">
                    <i class="bi bi-check"></i> Save
                </button>
                <button type="button" class="btn btn-sm btn-secondary" 
                        onclick="commentsManager.cancelEdit(${comment.id})">
                    <i class="bi bi-x"></i> Cancel
                </button>
            </form>
        </div>
    `;
    }

    async handleAddComment(e) {
        e.preventDefault();

        const form = e.target;
        const submitBtn = document.getElementById('submit-comment-btn');
        const textarea = document.getElementById('comment-text');
        const formData = new FormData(form);

        submitBtn.disabled = true;
        submitBtn.innerHTML = '<span class="spinner-border spinner-border-sm me-1"></span> Posting...';

        try {
            const response = await fetch(this.createUrl, {
                method: 'POST',
                body: formData,
            });

            const result = await response.json();

            if (result.success) {
                this.comments.push(result.comment);
                this.renderComments();

                textarea.value = '';
                this.updateCharCount(textarea);

                this.showSuccess('Comment posted successfully!');

                document.getElementById('comments-list').scrollIntoView({ behavior: 'smooth' });
            } else {
                this.showError(result.message || 'Failed to post comment.');
            }
        } catch (error) {
            console.error('Error posting comment:', error);
            this.showError('An error occurred while posting your comment.');
        } finally {
            submitBtn.disabled = false;
            submitBtn.innerHTML = '<i class="bi bi-send"></i> Post Comment';
        }
    }

    startEdit(commentId) {
        const commentEl = document.querySelector(`[data-comment-id="${commentId}"]`);
        if (!commentEl) return;

        const commentBody = commentEl.querySelector('.comment-body');
        const commentActions = commentEl.querySelector('.comment-actions');

        if (commentBody) commentBody.style.display = 'none';
        if (commentActions) commentActions.style.display = 'none';

        const editForm = commentEl.querySelector('.edit-form');
        if (editForm) {
            editForm.style.display = 'block';

            const form = editForm.querySelector('form');
            form.onsubmit = (e) => this.handleUpdateComment(e, commentId);
        }
    }

    cancelEdit(commentId) {
        const commentEl = document.querySelector(`[data-comment-id="${commentId}"]`);
        if (!commentEl) return;

        const commentBody = commentEl.querySelector('.comment-body');
        const commentActions = commentEl.querySelector('.comment-actions');

        if (commentBody) commentBody.style.display = 'block';
        if (commentActions) commentActions.style.display = 'block';

        const editForm = commentEl.querySelector('.edit-form');
        if (editForm) editForm.style.display = 'none';
    }

    async handleUpdateComment(e, commentId) {
        e.preventDefault();

        const form = e.target;
        const formData = new FormData(form);
        const submitBtn = form.querySelector('button[type="submit"]');

        // ADD DEBUGGING
        console.log('=== UPDATE COMMENT START ===');
        console.log('Comment ID:', commentId);
        console.log('Form data:');
        for (let [key, value] of formData.entries()) {
            console.log(`  ${key}: ${value}`);
        }
        console.log('Update URL:', this.updateUrl);

        submitBtn.disabled = true;
        submitBtn.innerHTML = '<span class="spinner-border spinner-border-sm me-1"></span> Saving...';

        try {
            const response = await fetch(this.updateUrl, {
                method: 'POST',
                body: formData,
            });

            console.log('Response status:', response.status);
            console.log('Response ok:', response.ok);

            const result = await response.json();
            console.log('Result:', result);

            if (result.success) {
                const index = this.comments.findIndex(c => c.id === commentId);
                if (index !== -1) {
                    this.comments[index].text = result.comment.text;
                    this.comments[index].updatedAt = result.comment.updatedAt;
                }

                this.renderComments();
                this.showSuccess('Comment updated successfully!');
            } else {
                console.error('Update failed:', result.message);
                this.showError(result.message || 'Failed to update comment.');
                submitBtn.disabled = false;
                submitBtn.innerHTML = '<i class="bi bi-check"></i> Save';
            }
        } catch (error) {
            console.error('Error updating comment:', error);
            console.error('Error stack:', error.stack);
            this.showError('An error occurred while updating your comment.');
            submitBtn.disabled = false;
            submitBtn.innerHTML = '<i class="bi bi-check"></i> Save';
        }
    }

    async deleteComment(commentId) {
        if (!confirm('Are you sure you want to delete this comment? This action cannot be undone.')) {
            return;
        }

        try {
            const formData = new FormData();
            formData.append('taskId', this.taskId);
            formData.append('id', commentId);

            const token = document.querySelector('input[name="__RequestVerificationToken"]').value;
            formData.append('__RequestVerificationToken', token);

            const response = await fetch(this.deleteUrl, {
                method: 'POST',
                body: formData,
            });

            const result = await response.json();

            if (result.success) {
                this.comments = this.comments.filter(c => c.id !== commentId);
                this.renderComments();
                this.showSuccess('Comment deleted successfully!');
            } else {
                this.showError(result.message || 'Failed to delete comment.');
            }
        } catch (error) {
            console.error('Error deleting comment:', error);
            this.showError('An error occurred while deleting the comment.');
        }
    }

    updateCharCount(textarea) {
        const charCount = document.getElementById('char-count');
        if (charCount) {
            charCount.textContent = textarea.value.length;
        }
    }

    showSuccess(message) {
        const alertDiv = document.createElement('div');
        alertDiv.className = 'alert alert-success alert-dismissible fade show';
        alertDiv.innerHTML = `
            ${message}
            <button type="button" class="btn-close" data-bs-dismiss="alert"></button>
        `;

        commentsSection?.parentElement?.insertBefore(alertDiv, commentsSection);

        setTimeout(() => {
            alertDiv.remove();
        }, 3000);
    }

    showError(message) {
        const alertDiv = document.createElement('div');
        alertDiv.className = 'alert alert-danger alert-dismissible fade show';
        alertDiv.innerHTML = `
            ${message}
            <button type="button" class="btn-close" data-bs-dismiss="alert"></button>
        `;

        commentsSection?.parentElement?.insertBefore(alertDiv, commentsSection);
    }

    escapeHtml(text) {
        const div = document.createElement('div');
        div.textContent = text;
        return div.innerHTML;
    }
}