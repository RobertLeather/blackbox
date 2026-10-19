FROM docker.io/kalilinux/kali-rolling

ENV DEBIAN_FRONTEND=noninteractive

# Install Metasploit from Kali apt (the Rapid7 GitHub install.sh under
# .github/scripts was removed and 404s). Also enable SSH for bb.agent.
RUN apt-get update \
    && apt-get install -y --no-install-recommends \
        ca-certificates \
        openssh-server \
        postgresql \
        postgresql-contrib \
        sudo \
        metasploit-framework \
    && rm -rf /var/lib/apt/lists/*

RUN mkdir -p /var/run/sshd \
    && ssh-keygen -A \
    && sed -i 's/#PermitRootLogin prohibit-password/PermitRootLogin yes/' /etc/ssh/sshd_config \
    && sed -i 's/#PasswordAuthentication yes/PasswordAuthentication yes/' /etc/ssh/sshd_config

RUN service postgresql start \
    && su postgres -c "psql -tc \"SELECT 1 FROM pg_roles WHERE rolname='msf'\" | grep -q 1 || createuser -s msf" \
    && su postgres -c "psql -tc \"SELECT 1 FROM pg_database WHERE datname='msf'\" | grep -q 1 || createdb -O msf msf" \
    && su postgres -c "psql -tc \"SELECT 1 FROM pg_database WHERE datname='msf_test'\" | grep -q 1 || createdb -O msf msf_test" \
    && PG_HBA="$(ls /etc/postgresql/*/main/pg_hba.conf | head -n1)" \
    && cp "$PG_HBA" "${PG_HBA}.bak" \
    && printf '%s\n' \
        "local all postgres trust" \
        "local all all trust" \
        "host all all 127.0.0.1/32 trust" \
        "host all all ::1/128 trust" \
        > "$PG_HBA" \
    && service postgresql restart

RUN useradd -m kaliuser \
    && echo "kaliuser:password" | chpasswd

WORKDIR /root

# sshd -D stays in the foreground as PID 1. `exec bash` exits immediately when
# Compose does not allocate a TTY, which put this container in a restart loop.
CMD ["/bin/bash", "-c", "service postgresql start >/dev/null 2>&1 || true; if command -v msfdb >/dev/null 2>&1; then msfdb reinit >/tmp/msfdb.log 2>&1 || true; fi; exec /usr/sbin/sshd -D"]
