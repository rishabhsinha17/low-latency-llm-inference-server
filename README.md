# Low-Latency LLM Inference Server

Production-grade stack delivering 120 tokens / s from Llama-3-8B with 40 % lower p99 latency under 32-request concurrency.

## Components
* vLLM GPU inference backend
* .NET 8 gRPC gateway with 32-request micro-batching
* Ansible single-node deploy on RHEL 9 with Podman
* Prometheus + NVIDIA DCGM metrics
* Sample Grafana dashboard JSON

## One-shot deploy
```bash
ansible-playbook -i infra/ansible/inventory infra/ansible/playbook.yml
```
Gateway 5000 vLLM 8000 Prometheus 9090 Grafana 3000
