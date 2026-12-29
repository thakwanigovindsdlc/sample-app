// (mock) src/App.tsx
import { useState, useEffect } from 'react'
import './App.css'

interface Task {
  id: string;
  title: string;
  isDone: boolean;
}

function App() {
  const [tasks, setTasks] = useState<Task[]>([]);
  const [title, setTitle] = useState('');
  const [loading, setLoading] = useState(false);

  const apiUrl = import.meta.env.VITE_API_URL || 'http://localhost:5251';

  const fetchTasks = async () => {
    setLoading(true);
    try {
      const res = await fetch(`${apiUrl}/api/tasks`);
      const data = await res.json();
      setTasks(data);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => { fetchTasks(); }, []);

  const handleAdd = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!title.trim()) return;
    const res = await fetch(`${apiUrl}/api/tasks`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ title })
    });
    if (res.ok) {
      setTitle('');
      fetchTasks();
    }
  };

  const handleToggle = async (task: Task) => {
    const res = await fetch(`${apiUrl}/api/tasks/${task.id}`, {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ isDone: !task.isDone })
    });
    if (res.ok) fetchTasks();
  };

  return (
    <div className="app">
      <h1>Tasks</h1>
      <form onSubmit={handleAdd}>
        <input
          value={title}
          onChange={e => setTitle(e.target.value)}
          placeholder="Add a task"
        />
        <button type="submit" disabled={loading}>Add</button>
      </form>
      <ul>
        {tasks.map(task => (
          <li key={task.id}>
            <input
              type="checkbox"
              checked={task.isDone}
              onChange={() => handleToggle(task)}
            />
            <span className={task.isDone ? 'done' : ''}>{task.title}</span>
          </li>
        ))}
      </ul>
    </div>
  )
}

export default App