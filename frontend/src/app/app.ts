import { Component, OnInit, signal } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ItemService, Item, CreateItemRequest } from './item.service';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, CommonModule, FormsModule],
  templateUrl: './app.html',
  styleUrl: './app.css'
})
export class App implements OnInit {
  protected readonly title = signal('Items Manager');
  protected items = signal<Item[]>([]);
  protected loading = signal(false);
  protected error = signal<string | null>(null);
  protected showForm = signal(false);

  protected newItem = signal<CreateItemRequest>({
    name: '',
    description: '',
    status: 'Active'
  });

  protected editingId = signal<number | null>(null);

  constructor(private itemService: ItemService) {}

  ngOnInit() {
    this.loadItems();
  }

  loadItems() {
    this.loading.set(true);
    this.error.set(null);
    this.itemService.getItems().subscribe({
      next: (data) => {
        this.items.set(data);
        this.loading.set(false);
      },
      error: (err) => {
        console.error('Error loading items:', err);
        this.error.set('Failed to load items. Make sure the backend is running.');
        this.loading.set(false);
      }
    });
  }

  toggleForm() {
    this.showForm.set(!this.showForm());
    if (!this.showForm()) {
      this.resetForm();
    }
  }

  resetForm() {
    this.newItem.set({ name: '', description: '', status: 'Active' });
    this.editingId.set(null);
  }

  createOrUpdateItem() {
    if (!this.newItem().name.trim()) {
      this.error.set('Item name is required');
      return;
    }

    this.loading.set(true);
    const request = this.newItem();

    if (this.editingId() !== null) {
      this.itemService.updateItem(this.editingId()!, request).subscribe({
        next: () => {
          this.loadItems();
          this.showForm.set(false);
          this.resetForm();
        },
        error: (err) => {
          console.error('Error updating item:', err);
          this.error.set('Failed to update item');
          this.loading.set(false);
        }
      });
    } else {
      this.itemService.createItem(request).subscribe({
        next: () => {
          this.loadItems();
          this.showForm.set(false);
          this.resetForm();
        },
        error: (err) => {
          console.error('Error creating item:', err);
          this.error.set('Failed to create item');
          this.loading.set(false);
        }
      });
    }
  }

  editItem(item: Item) {
    this.newItem.set({
      name: item.name,
      description: item.description,
      status: item.status
    });
    this.editingId.set(item.id);
    this.showForm.set(true);
  }

  deleteItem(id: number) {
    if (confirm('Are you sure you want to delete this item?')) {
      this.loading.set(true);
      this.itemService.deleteItem(id).subscribe({
        next: () => {
          this.loadItems();
        },
        error: (err) => {
          console.error('Error deleting item:', err);
          this.error.set('Failed to delete item');
          this.loading.set(false);
        }
      });
    }
  }

  updateItemName(value: string) {
    const current = this.newItem();
    this.newItem.set({ ...current, name: value });
  }

  updateItemDescription(value: string) {
    const current = this.newItem();
    this.newItem.set({ ...current, description: value });
  }

  updateItemStatus(value: string) {
    const current = this.newItem();
    this.newItem.set({ ...current, status: value });
  }
}


