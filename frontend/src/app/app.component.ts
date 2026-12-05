import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule, NgForm } from '@angular/forms';
import { HttpErrorResponse } from '@angular/common/http';
import { Student, StudentForm } from './student';
import { StudentService } from './student.service';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './app.component.html',
  styleUrl: './app.component.css'
})
export class AppComponent implements OnInit {
  private readonly studentService = inject(StudentService);

  students: Student[] = [];
  isLoading = true;
  isConnected = false;
  isSaving = false;
  modalOpen = false;
  search = '';
  errorMessage = '';
  toastMessage = '';
  editingId: number | null = null;
  form: StudentForm = this.emptyForm();

  ngOnInit(): void {
    this.loadStudents();
  }

  get filteredStudents(): Student[] {
    const query = this.search.trim().toLocaleLowerCase();
    if (!query) return this.students;

    return this.students.filter(student =>
      `${student.fullName} ${student.email} ${student.specialty} ${student.course}`
        .toLocaleLowerCase()
        .includes(query)
    );
  }

  get specialtyCount(): number {
    return new Set(this.students.map(student => student.specialty)).size;
  }

  loadStudents(): void {
    this.isLoading = true;
    this.errorMessage = '';
    this.studentService.getAll().subscribe({
      next: students => {
        this.students = students;
        this.isConnected = true;
        this.isLoading = false;
      },
      error: () => {
        this.isConnected = false;
        this.errorMessage = 'Не удалось подключиться к API. Проверьте, что запущены сервер и PostgreSQL.';
        this.isLoading = false;
      }
    });
  }

  openCreateModal(): void {
    this.editingId = null;
    this.form = this.emptyForm();
    this.errorMessage = '';
    this.modalOpen = true;
  }

  openEditModal(student: Student): void {
    this.editingId = student.id;
    this.form = {
      fullName: student.fullName,
      email: student.email,
      specialty: student.specialty,
      course: student.course
    };
    this.errorMessage = '';
    this.modalOpen = true;
  }

  closeModal(): void {
    if (!this.isSaving) this.modalOpen = false;
  }

  saveStudent(formDirective: NgForm): void {
    if (formDirective.invalid) {
      formDirective.control.markAllAsTouched();
      return;
    }

    this.isSaving = true;
    this.errorMessage = '';
    const request = this.editingId === null
      ? this.studentService.create(this.form)
      : this.studentService.update(this.editingId, this.form);

    request.subscribe({
      next: () => {
        this.isSaving = false;
        this.modalOpen = false;
        this.showToast(this.editingId === null ? 'Студент добавлен' : 'Изменения сохранены');
        this.loadStudents();
      },
      error: (error: HttpErrorResponse) => {
        this.isSaving = false;
        this.errorMessage = error.error?.message ?? 'Не удалось сохранить запись. Попробуйте ещё раз.';
      }
    });
  }

  deleteStudent(student: Student): void {
    const confirmed = window.confirm(`Удалить студента «${student.fullName}»?`);
    if (!confirmed) return;

    this.studentService.delete(student.id).subscribe({
      next: () => {
        this.students = this.students.filter(item => item.id !== student.id);
        this.showToast('Студент удалён');
      },
      error: () => this.showToast('Не удалось удалить запись')
    });
  }

  initials(name: string): string {
    return name.split(' ').filter(Boolean).slice(0, 2).map(part => part[0]).join('').toUpperCase();
  }

  avatarColor(id: number): string {
    const colors = ['#dce8ff', '#f7dfd6', '#e4e2fa', '#d9efe5', '#f5e8c8', '#d8eaf0'];
    return colors[id % colors.length];
  }

  private emptyForm(): StudentForm {
    return { fullName: '', email: '', specialty: '', course: 1 };
  }

  private showToast(message: string): void {
    this.toastMessage = message;
    window.setTimeout(() => {
      if (this.toastMessage === message) this.toastMessage = '';
    }, 2600);
  }
}

